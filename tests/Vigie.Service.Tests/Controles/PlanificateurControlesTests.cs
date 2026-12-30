using Vigie.Core;
using Vigie.Core.Stockage;
using Vigie.Service.Calme;
using Vigie.Service.Controles;

namespace Vigie.Service.Tests.Controles;

public sealed class PlanificateurControlesTests
{
    [Fact]
    public async Task Interruption_lourde_reprend_les_restants_apres_quinze_minutes_sans_marquer_trop_tot()
    {
        using var dossier = new DossierEssai();
        var horloge = new HorlogePlanificateur(new DateTimeOffset(2026, 12, 21, 8, 0, 0, TimeSpan.Zero));
        var magasin = MagasinVigie.Ouvrir(dossier.Racine, horloge: horloge);
        magasin.MettreAJourEtat(etat => etat.NomPoste = "Accueil");
        var calme = new CalmePilotable();
        var journal = new JournalAppels();
        var controles = new IControle[]
        {
            new ControleJournal("L1", Cout.Lourd, journal, apres: () => calme.Interrompre()),
            new ControleJournal("L2", Cout.Lourd, journal),
            new ControleJournal("L3", Cout.Lourd, journal),
        };

        using var planificateur = Creer(magasin, calme, horloge, controles);
        await planificateur.LancerMaintenant(Cout.Lourd);

        Assert.Equal(["L1"], journal.Codes);
        Assert.Equal(["L1"], planificateur.LourdsFaits);
        Assert.Null(magasin.RechargerEtat().Taches.ControlesLourds.DerniereReussite);

        calme.Retablir();
        horloge.Avancer(TimeSpan.FromMinutes(14));
        await planificateur.LancerMaintenant(Cout.Lourd);
        Assert.Equal(["L1"], journal.Codes);
        Assert.Null(magasin.RechargerEtat().Taches.ControlesLourds.DerniereReussite);

        horloge.Avancer(TimeSpan.FromMinutes(1));
        await planificateur.LancerMaintenant(Cout.Lourd);

        Assert.Equal(["L1", "L2", "L3"], journal.Codes);
        Assert.Empty(planificateur.LourdsFaits);
        Assert.NotNull(magasin.RechargerEtat().Taches.ControlesLourds.DerniereReussite);
        var derniers = magasin.LireDerniersResultats("Accueil");
        Assert.Equal(3, derniers.Count);
    }

    [Fact]
    public async Task Executions_automatiques_et_manuelles_ne_se_chevauchent_pas()
    {
        using var dossier = new DossierEssai();
        var horloge = new HorlogePlanificateur(new DateTimeOffset(2026, 12, 21, 8, 0, 0, TimeSpan.Zero));
        var magasin = MagasinVigie.Ouvrir(dossier.Racine, horloge: horloge);
        magasin.MettreAJourEtat(etat => etat.NomPoste = "Accueil");
        var compteur = new CompteurConcurrence();
        var controles = new IControle[]
        {
            new ControleLent("S1", compteur),
        };

        using var planificateur = Creer(magasin, new CalmePilotable(), horloge, controles);
        var premier = planificateur.LancerMaintenant(Cout.Leger);
        var second = planificateur.DeclencherEvenement();
        await Task.WhenAll(premier, second);

        Assert.Equal(1, compteur.Maximum);
        Assert.Equal(2, compteur.Total);
    }

    [Fact]
    public async Task Rattrapage_au_demarrage_si_derniere_reussite_absente()
    {
        using var dossier = new DossierEssai();
        var horloge = new HorlogePlanificateur(new DateTimeOffset(2026, 12, 21, 8, 0, 0, TimeSpan.Zero));
        var magasin = MagasinVigie.Ouvrir(dossier.Racine, horloge: horloge);
        magasin.MettreAJourEtat(etat => etat.NomPoste = "Accueil");
        var journal = new JournalAppels();
        var controles = new IControle[]
        {
            new ControleJournal("S1", Cout.Leger, journal),
        };

        using var planificateur = Creer(
            magasin,
            new CalmePilotable(),
            horloge,
            controles,
            delaiDemarrage: TimeSpan.FromMinutes(2));
        planificateur.Demarrer();
        await Task.Delay(30);
        Assert.Empty(journal.Codes);

        horloge.Avancer(TimeSpan.FromMinutes(2));
        var limite = DateTime.UtcNow + TimeSpan.FromSeconds(3);
        while (journal.Codes.Count == 0 && DateTime.UtcNow < limite)
        {
            await Task.Delay(20);
        }

        Assert.Equal(["S1"], journal.Codes);
        Assert.NotNull(magasin.RechargerEtat().Taches.ControlesLegers.DerniereReussite);
    }

    private static PlanificateurControles Creer(
        MagasinVigie magasin,
        CalmePilotable calme,
        TimeProvider horloge,
        IReadOnlyList<IControle> controles,
        TimeSpan? delaiDemarrage = null) =>
        new(
            magasin,
            calme.Detecteur,
            horloge,
            delaiDemarrage ?? TimeSpan.Zero,
            () => true,
            () => ContexteExecution.Defaut,
            controles,
            intervalleLegers: TimeSpan.FromMinutes(15),
            intervalleLourds: TimeSpan.FromHours(6),
            pauseApresInterruption: TimeSpan.FromMinutes(15));

    private sealed class CalmePilotable
    {
        private readonly object _verrou = new();
        private bool _interrompre;

        public DetecteurCalme Detecteur { get; }

        public CalmePilotable()
        {
            Detecteur = new DetecteurCalme(
                new InactivitePilotable(this),
                new ProcesseurCalme(),
                new PleinEcranCalme(),
                new Secteur());
        }

        public void Interrompre()
        {
            lock (_verrou)
            {
                _interrompre = true;
            }
        }

        public void Retablir()
        {
            lock (_verrou)
            {
                _interrompre = false;
            }
        }

        public MesureInactivite Lire()
        {
            lock (_verrou)
            {
                return _interrompre
                    ? new MesureInactivite(true, true, [0], pleinEcran: false)
                    : MesureInactivite.AucuneSession;
            }
        }
    }

    private sealed class InactivitePilotable : IInactiviteSessions
    {
        private readonly CalmePilotable _calme;

        public InactivitePilotable(CalmePilotable calme) => _calme = calme;

        public MesureInactivite Lire() => _calme.Lire();
    }

    private sealed class ProcesseurCalme : IOccupationProcesseur
    {
        public double PourcentDerniereMinute() => 5;

        public double PourcentCourant() => 5;
    }

    private sealed class PleinEcranCalme : IPleinEcran
    {
        public bool EstActif() => false;
    }

    private sealed class Secteur : IAlimentationSecteur
    {
        public bool SurBatterie() => false;
    }

    private sealed class JournalAppels
    {
        private readonly object _verrou = new();
        private readonly List<string> _codes = [];

        public IReadOnlyList<string> Codes
        {
            get
            {
                lock (_verrou)
                {
                    return _codes.ToArray();
                }
            }
        }

        public void Ajouter(string code)
        {
            lock (_verrou)
            {
                _codes.Add(code);
            }
        }
    }

    private sealed class ControleJournal : IControle
    {
        private readonly JournalAppels _journal;
        private readonly Action? _apres;

        public ControleJournal(string code, Cout cout, JournalAppels journal, Action? apres = null)
        {
            Code = code;
            Cout = cout;
            _journal = journal;
            _apres = apres;
        }

        public string Code { get; }

        public Groupe Groupe => Groupe.Systeme;

        public Cout Cout { get; }

        public Contexte Contexte => Contexte.Service;

        public RolePoste Roles => RolePoste.Tous;

        public Task<ResultatControle> ExecuterAsync(CancellationToken jeton)
        {
            jeton.ThrowIfCancellationRequested();
            _journal.Ajouter(Code);
            _apres?.Invoke();
            return Task.FromResult(new ResultatControle(Code, Niveau.EnOrdre, DateTimeOffset.UtcNow, Contexte));
        }
    }

    private sealed class CompteurConcurrence
    {
        private int _actuel;
        private int _maximum;
        private int _total;

        public int Maximum => _maximum;

        public int Total => _total;

        public void Entrer()
        {
            var actuel = Interlocked.Increment(ref _actuel);
            Interlocked.Increment(ref _total);
            int observe;
            do
            {
                observe = _maximum;
                if (actuel <= observe)
                {
                    return;
                }
            }
            while (Interlocked.CompareExchange(ref _maximum, actuel, observe) != observe);
        }

        public void Sortir() => Interlocked.Decrement(ref _actuel);
    }

    private sealed class ControleLent : IControle
    {
        private readonly CompteurConcurrence _compteur;

        public ControleLent(string code, CompteurConcurrence compteur)
        {
            Code = code;
            _compteur = compteur;
        }

        public string Code { get; }

        public Groupe Groupe => Groupe.Systeme;

        public Cout Cout => Cout.Leger;

        public Contexte Contexte => Contexte.Service;

        public RolePoste Roles => RolePoste.Tous;

        public async Task<ResultatControle> ExecuterAsync(CancellationToken jeton)
        {
            _compteur.Entrer();
            try
            {
                await Task.Delay(80, jeton);
                return new ResultatControle(Code, Niveau.EnOrdre, DateTimeOffset.UtcNow, Contexte);
            }
            finally
            {
                _compteur.Sortir();
            }
        }
    }

    private sealed class HorlogePlanificateur : TimeProvider
    {
        private readonly object _verrou = new();
        private readonly List<Minuteur> _minuteurs = [];
        private DateTimeOffset _utc;

        public HorlogePlanificateur(DateTimeOffset utc) => _utc = utc.ToUniversalTime();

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
            List<Minuteur> echus;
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
            var minuteur = new Minuteur(this, callback, state, period);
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

        internal void Retirer(Minuteur minuteur)
        {
            lock (_verrou)
            {
                _minuteurs.Remove(minuteur);
            }
        }

        internal sealed class Minuteur : ITimer
        {
            private readonly HorlogePlanificateur _horloge;
            private readonly TimerCallback _callback;
            private readonly object? _state;
            private readonly TimeSpan _period;
            private DateTimeOffset? _echeance;
            private bool _dispose;

            public Minuteur(HorlogePlanificateur horloge, TimerCallback callback, object? state, TimeSpan period)
            {
                _horloge = horloge;
                _callback = callback;
                _state = state;
                _period = period;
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

                _echeance = _period > TimeSpan.Zero ? _horloge.GetUtcNow() + _period : null;
                _callback(_state);
            }
        }
    }
}
