namespace Vigie.Core.Tests;

/// <summary>
/// Horloge de test avec minuteurs, pour les délais 10 s / 60 s sans attendre.
/// </summary>
internal sealed class HorlogeEssai : TimeProvider
{
    private readonly object _verrou = new();
    private readonly List<MinuteurEssai> _minuteurs = [];
    private DateTimeOffset _utc;

    public HorlogeEssai(DateTimeOffset utc) => _utc = utc.ToUniversalTime();

    public override DateTimeOffset GetUtcNow()
    {
        lock (_verrou)
        {
            return _utc;
        }
    }

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public void Avancer(TimeSpan duree)
    {
        List<MinuteurEssai> echus;
        lock (_verrou)
        {
            _utc += duree;
            echus = _minuteurs.Where(m => m.EstEchu(_utc)).ToList();
        }

        foreach (var minuteur in echus)
        {
            minuteur.Declencher();
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var minuteur = new MinuteurEssai(this, callback, state, dueTime, period);
        lock (_verrou)
        {
            _minuteurs.Add(minuteur);
            if (dueTime == TimeSpan.Zero)
            {
                minuteur.MarquerEchu();
            }
            else if (dueTime > TimeSpan.Zero)
            {
                minuteur.Armer(_utc + dueTime);
            }
        }

        if (dueTime == TimeSpan.Zero)
        {
            minuteur.Declencher();
        }

        return minuteur;
    }

    internal void Retirer(MinuteurEssai minuteur)
    {
        lock (_verrou)
        {
            _minuteurs.Remove(minuteur);
        }
    }

    internal sealed class MinuteurEssai : ITimer
    {
        private readonly HorlogeEssai _horloge;
        private readonly TimerCallback _callback;
        private readonly object? _state;
        private readonly TimeSpan _period;
        private DateTimeOffset? _echeance;
        private bool _dispose;

        public MinuteurEssai(
            HorlogeEssai horloge,
            TimerCallback callback,
            object? state,
            TimeSpan dueTime,
            TimeSpan period)
        {
            _horloge = horloge;
            _callback = callback;
            _state = state;
            _period = period;
            _ = dueTime;
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            if (_dispose)
            {
                return false;
            }

            if (dueTime == Timeout.InfiniteTimeSpan)
            {
                _echeance = null;
                return true;
            }

            Armer(_horloge.GetUtcNow() + dueTime);
            return true;
        }

        public void Dispose()
        {
            _dispose = true;
            _echeance = null;
            _horloge.Retirer(this);
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }

        internal void Armer(DateTimeOffset echeance) => _echeance = echeance;

        internal void MarquerEchu() => _echeance = _horloge.GetUtcNow();

        internal bool EstEchu(DateTimeOffset maintenant) =>
            !_dispose && _echeance is { } echeance && maintenant >= echeance;

        internal void Declencher()
        {
            if (_dispose)
            {
                return;
            }

            if (_period > TimeSpan.Zero)
            {
                _echeance = _horloge.GetUtcNow() + _period;
            }
            else
            {
                _echeance = null;
            }

            _callback(_state);
        }
    }
}
