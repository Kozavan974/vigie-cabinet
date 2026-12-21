namespace Vigie.Service.Tests.Budget;

internal sealed class HorlogeControlee : TimeProvider
{
    private readonly object _verrou = new();
    private readonly List<Minuteur> _minuteurs = [];
    private DateTimeOffset _utc;

    public HorlogeControlee(DateTimeOffset? debut = null)
    {
        _utc = (debut ?? new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.FromHours(4))).ToUniversalTime();
    }

    public override DateTimeOffset GetUtcNow()
    {
        lock (_verrou)
        {
            return _utc;
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var minuteur = new Minuteur(this, callback, state);
        minuteur.Change(dueTime, period);
        lock (_verrou)
        {
            _minuteurs.Add(minuteur);
        }

        return minuteur;
    }

    public void Avancer(TimeSpan duree)
    {
        List<Minuteur> dus;
        lock (_verrou)
        {
            _utc += duree;
            dus = _minuteurs.Where(m => m.EstDu(_utc)).ToList();
        }

        foreach (var minuteur in dus)
        {
            minuteur.Declencher();
        }
    }

    private sealed class Minuteur : ITimer
    {
        private readonly HorlogeControlee _horloge;
        private readonly TimerCallback _callback;
        private readonly object? _state;
        private DateTimeOffset? _prochain;
        private TimeSpan _periode;
        private bool _dispose;

        public Minuteur(HorlogeControlee horloge, TimerCallback callback, object? state)
        {
            _horloge = horloge;
            _callback = callback;
            _state = state;
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            if (_dispose)
            {
                return false;
            }

            _periode = period;
            if (dueTime == Timeout.InfiniteTimeSpan)
            {
                _prochain = null;
            }
            else
            {
                _prochain = _horloge.GetUtcNow() + dueTime;
            }

            return true;
        }

        public bool EstDu(DateTimeOffset maintenant) =>
            !_dispose && _prochain is DateTimeOffset prochain && maintenant >= prochain;

        public void Declencher()
        {
            if (_dispose || _prochain is null)
            {
                return;
            }

            if (_periode > TimeSpan.Zero && _periode != Timeout.InfiniteTimeSpan)
            {
                _prochain = _horloge.GetUtcNow() + _periode;
            }
            else
            {
                _prochain = null;
            }

            _callback(_state);
        }

        public void Dispose() => _dispose = true;

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
