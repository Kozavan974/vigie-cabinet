using Vigie.Service.Calme;

namespace Vigie.Service.Tests.Calme;

public sealed class DetecteurCalmeTests
{
    [Fact]
    public void Session_ouverte_sans_reponse_d_icone_n_est_pas_calme()
    {
        var detecteur = Detecteur(
            MesureInactivite.SansReponse,
            cpu: 5,
            pleinEcran: false,
            batterie: false);

        Assert.False(detecteur.EstCalme(pourTacheLourde: true));
        Assert.True(detecteur.DoitInterrompre());
    }

    [Fact]
    public void Session_inactive_quinze_minutes_processeur_bas_est_calme()
    {
        var detecteur = Detecteur(
            new MesureInactivite(true, true, [15 * 60], pleinEcran: false),
            cpu: 10,
            pleinEcran: false,
            batterie: false);

        Assert.True(detecteur.EstCalme(pourTacheLourde: true));
        Assert.False(detecteur.DoitInterrompre());
    }

    [Fact]
    public void Batterie_explicite_bloque_les_taches_lourdes()
    {
        var detecteur = Detecteur(
            MesureInactivite.AucuneSession,
            cpu: 5,
            pleinEcran: false,
            batterie: true);

        Assert.False(detecteur.EstCalme(pourTacheLourde: true));
        Assert.True(detecteur.EstCalme(pourTacheLourde: false));
    }

    [Fact]
    public void Alimentation_inconnue_ne_bloque_pas()
    {
        Assert.False(SondeAlimentationWindows.EstHorsSecteur(255));
        Assert.False(SondeAlimentationWindows.EstHorsSecteur(1));
        Assert.True(SondeAlimentationWindows.EstHorsSecteur(0));

        var detecteur = Detecteur(
            MesureInactivite.AucuneSession,
            cpu: 5,
            pleinEcran: false,
            batterie: SondeAlimentationWindows.EstHorsSecteur(255));

        Assert.True(detecteur.EstCalme(pourTacheLourde: true));
    }

    [Fact]
    public void Processeur_a_vingt_pour_cent_n_est_pas_calme()
    {
        var detecteur = Detecteur(
            MesureInactivite.AucuneSession,
            cpu: 20,
            pleinEcran: false,
            batterie: false);

        Assert.False(detecteur.EstCalme(pourTacheLourde: false));
    }

    [Fact]
    public void Plein_ecran_interrompt()
    {
        var detecteur = Detecteur(
            new MesureInactivite(true, true, [20 * 60], pleinEcran: true),
            cpu: 5,
            pleinEcran: false,
            batterie: false);

        Assert.False(detecteur.EstCalme(pourTacheLourde: true));
        Assert.True(detecteur.DoitInterrompre());
    }

    private static DetecteurCalme Detecteur(
        MesureInactivite mesure,
        double cpu,
        bool pleinEcran,
        bool batterie) =>
        new(
            new InactiviteFixe(mesure),
            new ProcesseurFixe(cpu),
            new PleinEcranFixe(pleinEcran),
            new AlimentationFixe(batterie));

    private sealed class InactiviteFixe : IInactiviteSessions
    {
        private readonly MesureInactivite _mesure;

        public InactiviteFixe(MesureInactivite mesure) => _mesure = mesure;

        public MesureInactivite Lire() => _mesure;
    }

    private sealed class ProcesseurFixe : IOccupationProcesseur
    {
        private readonly double _cpu;

        public ProcesseurFixe(double cpu) => _cpu = cpu;

        public double PourcentDerniereMinute() => _cpu;

        public double PourcentCourant() => _cpu;
    }

    private sealed class PleinEcranFixe : IPleinEcran
    {
        private readonly bool _actif;

        public PleinEcranFixe(bool actif) => _actif = actif;

        public bool EstActif() => _actif;
    }

    private sealed class AlimentationFixe : IAlimentationSecteur
    {
        private readonly bool _batterie;

        public AlimentationFixe(bool batterie) => _batterie = batterie;

        public bool SurBatterie() => _batterie;
    }
}
