using System.ServiceProcess;
using Vigie.Service;

namespace Vigie.Service.Tests;

public sealed class AlimentationDemarrageTests
{
    [Fact]
    public void Mise_en_veille_est_exposee()
    {
        var observateur = new ObservateurAlimentation(new LecteurFixe(TypeDemarrage.Complet));

        Assert.True(observateur.TraiterDiffusion(PowerBroadcastStatus.QuerySuspend));
        Assert.True(observateur.TraiterDiffusion(PowerBroadcastStatus.Suspend));

        Assert.True(observateur.EnVeille);
        Assert.Equal(
            [EvenementCycle.VeilleDemandee, EvenementCycle.Veille],
            observateur.Evenements);
    }

    [Theory]
    [InlineData(PowerBroadcastStatus.ResumeSuspend)]
    [InlineData(PowerBroadcastStatus.ResumeAutomatic)]
    [InlineData(PowerBroadcastStatus.ResumeCritical)]
    public void Reprise_relit_le_type_de_demarrage(PowerBroadcastStatus statut)
    {
        var observateur = new ObservateurAlimentation(new LecteurFixe(TypeDemarrage.VeilleProlongee));
        observateur.TraiterDiffusion(PowerBroadcastStatus.Suspend);

        Assert.True(observateur.TraiterDiffusion(statut));

        Assert.False(observateur.EnVeille);
        Assert.Equal(TypeDemarrage.VeilleProlongee, observateur.DernierTypeDemarrage);
        Assert.Equal(EvenementCycle.Reprise, observateur.Evenements[^1]);
    }

    [Fact]
    public void Demarrage_rapide_apres_veille_est_traite_comme_arret_puis_demarrage()
    {
        var observateur = new ObservateurAlimentation(new LecteurFixe(TypeDemarrage.Rapide));
        observateur.TraiterDiffusion(PowerBroadcastStatus.Suspend);
        observateur.TraiterDiffusion(PowerBroadcastStatus.ResumeAutomatic);

        Assert.Equal(TypeDemarrage.Rapide, observateur.DernierTypeDemarrage);
        Assert.Equal(
            [EvenementCycle.Veille, EvenementCycle.Arret, EvenementCycle.Demarrage],
            observateur.Evenements);
    }

    [Fact]
    public void Reprise_avec_type_inconnu_reste_une_reprise()
    {
        var observateur = new ObservateurAlimentation(new LecteurFixe(TypeDemarrage.Inconnu));
        observateur.TraiterDiffusion(PowerBroadcastStatus.Suspend);
        observateur.TraiterDiffusion(PowerBroadcastStatus.ResumeSuspend);

        Assert.Equal(EvenementCycle.Reprise, observateur.Evenements[^1]);
        Assert.DoesNotContain(EvenementCycle.Arret, observateur.Evenements);
    }

    [Fact]
    public void Notification_d_arret_est_exposee()
    {
        var observateur = new ObservateurAlimentation(new LecteurFixe(TypeDemarrage.Complet));
        observateur.SignalerArret();

        Assert.Equal([EvenementCycle.Arret], observateur.Evenements);
    }

    [Theory]
    [InlineData("0", TypeDemarrage.Complet)]
    [InlineData("1", TypeDemarrage.Rapide)]
    [InlineData("2", TypeDemarrage.VeilleProlongee)]
    public void Xml_evenement_27_donne_le_type(string valeur, TypeDemarrage attendu)
    {
        var xml = "<Event><EventData><Data Name=\"BootType\">" + valeur + "</Data></EventData></Event>";
        Assert.Equal(attendu, LecteurDemarrageWindows.InterpreterXml(xml));
    }

    [Fact]
    public void Xml_sans_boot_type_donne_inconnu()
    {
        Assert.Equal(TypeDemarrage.Inconnu, LecteurDemarrageWindows.InterpreterXml("<Event></Event>"));
        Assert.Equal(TypeDemarrage.Inconnu, LecteurDemarrageWindows.InterpreterXml(null));
        Assert.Equal(TypeDemarrage.Inconnu, LecteurDemarrageWindows.InterpreteValeur("9"));
    }

    [Fact]
    public void Xml_trop_grand_donne_inconnu()
    {
        var xml = new string('a', LecteurDemarrageWindows.TailleMaxXml + 1);
        Assert.Equal(TypeDemarrage.Inconnu, LecteurDemarrageWindows.InterpreterXml(xml));
    }

    [Fact]
    public void Lecteur_windows_en_erreur_ne_leve_pas()
    {
        var lecteur = new LecteurDemarrageWindows();
        var type = lecteur.Lire();
        Assert.True(Enum.IsDefined(type));
    }

    [Fact]
    public void Capacites_windows_ne_levent_pas()
    {
        var capacites = new CapacitesVeilleWindows();
        _ = capacites.EstVeilleModerne();
    }

    [Fact]
    public void Priorite_basse_ne_fait_pas_tomber_le_processus()
    {
        var exception = Record.Exception(PrioriteBasse.Appliquer);
        Assert.Null(exception);
    }
}
