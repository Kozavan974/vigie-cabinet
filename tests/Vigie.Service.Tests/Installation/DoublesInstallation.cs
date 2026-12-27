using Vigie.Service.Installation;
using Vigie.Service.Reseau;

namespace Vigie.Service.Tests.Installation;

internal sealed class ElevationFixe : IElevationProcessus
{
    public ElevationFixe(bool eleve) => Eleve = eleve;

    public bool Eleve { get; set; }

    public bool EstEleve() => Eleve;
}

internal sealed class PortsFixes : IDetecteurPortsVigie
{
    public bool TcpOk { get; set; } = true;

    public bool UdpOk { get; set; } = true;

    public ServiceMemoire? Service { get; set; }

    public bool TcpLibre(int port) => Service is { EnMarche: true } ? false : TcpOk;

    public bool UdpLibre(int port) => Service is { EnMarche: true } ? false : UdpOk;
}

internal sealed class AclMemoire : IGestionnaireAcl
{
    public bool ProgrammeOk { get; set; } = true;

    public bool DonneesOk { get; set; } = true;

    public bool SecretsOk { get; set; } = true;

    public bool SecretsAppliques { get; private set; }

    public void AppliquerProgramme(string dossier) => Directory.CreateDirectory(dossier);

    public void AppliquerDonnees(string dossier) => Directory.CreateDirectory(dossier);

    public int RouverturesSecrets { get; private set; }

    public void AppliquerSecrets(string dossier)
    {
        Directory.CreateDirectory(dossier);
        SecretsAppliques = true;
        SecretsVerrouilles = true;
    }

    public bool SecretsVerrouilles { get; private set; }

    public void RouvrirSecrets(string dossier)
    {
        Directory.CreateDirectory(dossier);
        RouverturesSecrets++;
        SecretsVerrouilles = false;
    }

    public void AppliquerMisDeCote(string dossier) => Directory.CreateDirectory(dossier);

    public bool ProgrammeConforme(string dossier) => ProgrammeOk;

    public bool DonneesConformes(string dossier) => DonneesOk;

    public bool SecretsConformes(string dossier) => SecretsOk && SecretsAppliques;
}

internal sealed class ServiceMemoire : IGestionnaireServiceWindows
{
    public bool Existe { get; set; }

    public bool EnMarche { get; set; }

    public bool LocalSystem { get; set; } = true;

    public bool Auto { get; set; } = true;

    public bool Recovery { get; set; } = true;

    public List<string> Journal { get; } = [];

    public void CreerEtConfigurer(string cheminExecutable)
    {
        Journal.Add("creer");
        Existe = true;
        LocalSystem = true;
        Auto = true;
        Recovery = true;
    }

    public void Demarrer()
    {
        Journal.Add("demarrer");
        EnMarche = true;
    }

    public void Arreter()
    {
        Journal.Add("arreter");
        EnMarche = false;
    }

    public void Supprimer()
    {
        Journal.Add("supprimer");
        Existe = false;
        EnMarche = false;
    }

    public EtatServiceWindows LireEtat() => new()
    {
        Existe = Existe,
        LocalSystem = LocalSystem,
        DemarrageAutomatiqueNonDiffere = Auto,
        RecuperationConfiguree = Recovery,
        EnMarche = EnMarche,
    };
}

internal sealed class IconeMemoire : IInscriptionIconeSession
{
    public bool Inscrite { get; private set; }

    public void Inscrire(string cheminTray) => Inscrite = true;

    public void Retirer() => Inscrite = false;

    public bool EstInscrite() => Inscrite;
}

internal sealed class RaccourciMemoire : IRaccourciMenuDemarrer
{
    public bool Present { get; private set; }

    public void Creer(string cheminCible) => Present = true;

    public void Retirer() => Present = false;
}

internal sealed class SignatureFixe : ISignatureProgrammes
{
    public bool Signes { get; set; } = true;

    public bool TousSignes(string dossierProgramme) => Signes;
}

internal sealed class CanalFixe : ISondeCanalNomme
{
    public bool Ok { get; set; } = true;

    public bool Joignable() => Ok;
}

internal sealed class EcouteFixe : ISondeEcoutePorts
{
    public bool Tcp { get; set; }

    public bool Udp { get; set; }

    public bool TcpEnEcoute(int port) => Tcp;

    public bool UdpEnEcoute(int port) => Udp;
}

internal sealed class EcouteRetardee : ISondeEcoutePorts
{
    private int _lectures;

    public int LecturesAvantEcoute { get; set; } = 3;

    public bool TcpEnEcoute(int port) => Pret();

    public bool UdpEnEcoute(int port) => Pret();

    private bool Pret()
    {
        _lectures++;
        return _lectures > LecturesAvantEcoute;
    }
}

internal sealed class NotifierMemoire : INotifierDesinstallation
{
    public int Appels { get; private set; }

    public void SignalerAuServeurSiJoignable() => Appels++;
}

internal sealed class MisDeCoteMemoire : IGestionnaireFichiersMisDeCote
{
    public bool Fichiers { get; set; }

    public ChoixFichiersMisDeCote? DernierChoix { get; private set; }

    public bool NoteCreee { get; private set; }

    public string DossierDestination { get; }

    public MisDeCoteMemoire(string destination) => DossierDestination = destination;

    public bool ADesFichiers() => Fichiers;

    public void Appliquer(ChoixFichiersMisDeCote choix)
    {
        DernierChoix = choix;
        if (choix == ChoixFichiersMisDeCote.Garder && Fichiers)
        {
            Directory.CreateDirectory(DossierDestination);
            File.WriteAllText(Path.Combine(DossierDestination, "LISEZMOI.txt"), "origine");
            NoteCreee = true;
        }
    }
}
