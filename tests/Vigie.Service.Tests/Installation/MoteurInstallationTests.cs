using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Vigie.Service.Installation;
using Vigie.Service.Reseau;

namespace Vigie.Service.Tests.Installation;

public sealed class MoteurInstallationTests
{
    [Fact]
    public void Refus_si_non_eleve()
    {
        using var env = new EnvInstall(eleve: false);
        var resultat = env.Moteur.Executer(env.Demande("serveur"));
        Assert.False(resultat.Ok);
        Assert.Equal("nonEleve", resultat.Motif);
        Assert.False(env.Service.Existe);
    }

    [Fact]
    public void Arret_si_port_tcp_occupe()
    {
        using var env = new EnvInstall();
        env.Ports.TcpOk = false;
        var resultat = env.Moteur.Executer(env.Demande("serveur"));
        Assert.False(resultat.Ok);
        Assert.Equal("portsOccupes", resultat.Motif);
        Assert.False(env.Service.Existe);
    }

    [Fact]
    public void Arret_si_port_udp_occupe()
    {
        using var env = new EnvInstall();
        env.Ports.UdpOk = false;
        var resultat = env.Moteur.Executer(env.Demande("serveur"));
        Assert.Equal("portsOccupes", resultat.Motif);
    }

    [Theory]
    [InlineData("posteUnique")]
    [InlineData("posteCabinet")]
    [InlineData("posteADistance")]
    [InlineData("posteAccesDistant")]
    public void Aucune_regle_pare_feu_hors_serveur(string role)
    {
        using var env = new EnvInstall();
        env.Ecoute.Tcp = false;
        env.Ecoute.Udp = false;
        var resultat = env.Moteur.Executer(env.Demande(role));
        Assert.True(resultat.Ok, resultat.Motif);
        Assert.Empty(env.PareFeu.ReglesPermanentes);
        Assert.False(env.PareFeu.AReglesPermanentes);
    }

    [Fact]
    public void Ordre_etat_autorite_parefeu_avant_service()
    {
        using var env = new EnvInstall();
        env.Ecoute.Tcp = true;
        env.Ecoute.Udp = true;
        env.Signature.Signes = false;
        var resultat = env.Moteur.Executer(env.Demande("serveur"));
        Assert.True(resultat.Ok, resultat.Motif + " " + string.Join(",", resultat.Verification?.Points.Select(p => p.Cle + ":" + p.Niveau) ?? []));
        Assert.Equal(
            new[] { "elevation", "portsLibres", "acl", "etat", "autoritePareFeu", "secrets", "service", "icone", "verification" },
            resultat.Etapes);
        Assert.True(env.PareFeu.AReglesPermanentes);
        Assert.True(env.Acl.SecretsAppliques);
        Assert.Empty(Directory.GetFiles(env.Racine, "*.pfx", SearchOption.AllDirectories));
        var magasin = MagasinVigie.Ouvrir(env.Racine);
        Assert.Equal("serveur", magasin.Etat.Role);
        Assert.False(string.IsNullOrWhiteSpace(magasin.Etat.Cabinet.IdentifiantCabinet));
        Assert.True(magasin.Etat.FenetreAppairage.Ouverte);
        Assert.True(File.Exists(Path.Combine(magasin.DossierAutorite, "autorite.cer")));
        Assert.True(File.Exists(Path.Combine(magasin.DossierAutorite, "serveur.cer")));
    }

    [Fact]
    public void Client_n_ecrit_aucun_pfx()
    {
        using var env = new EnvInstall();
        var resultat = env.Moteur.Executer(env.Demande("posteCabinet"));
        Assert.True(resultat.Ok, resultat.Motif);
        Assert.Empty(Directory.GetFiles(env.Racine, "*.pfx", SearchOption.AllDirectories));
        Assert.DoesNotContain("autoritePareFeu", resultat.Etapes);
    }

    [Fact]
    public void Ports_occupes_par_un_tiers_restent_un_echec()
    {
        using var env = new EnvInstall();
        env.Ports.TcpOk = false;
        env.Service.Existe = false;
        env.Service.EnMarche = false;
        var resultat = env.Moteur.Executer(env.Demande("serveur"));
        Assert.False(resultat.Ok);
        Assert.Equal("portsOccupes", resultat.Motif);
        Assert.DoesNotContain("portsVigie", resultat.Etapes);
    }

    [Fact]
    public void Reessai_si_vigie_tient_deja_les_ports()
    {
        using var env = new EnvInstall();
        env.Ecoute.Tcp = true;
        env.Ecoute.Udp = true;
        env.Ports.Service = env.Service;
        var premier = env.Moteur.Executer(env.Demande("serveur"));
        Assert.True(premier.Ok, premier.Motif);
        Assert.False(string.IsNullOrWhiteSpace(premier.CodeCabinet));

        env.Canal.Ok = false;
        var second = env.Moteur.Executer(env.Demande("serveur"));
        Assert.Contains("portsVigie", second.Etapes);
        Assert.Equal(premier.CodeCabinet, second.CodeCabinet);
        Assert.True(env.Acl.SecretsVerrouilles);
        Assert.True(env.Acl.RouverturesSecrets >= 2);
    }

    [Fact]
    public void Autorite_partielle_au_reessai_est_une_erreur()
    {
        using var env = new EnvInstall();
        env.Ecoute.Tcp = true;
        env.Ecoute.Udp = true;
        var premier = env.Moteur.Executer(env.Demande("serveur"));
        Assert.True(premier.Ok, premier.Motif);

        var secret = Path.Combine(env.Racine, "secrets", "codeCabinet.bin");
        Assert.True(File.Exists(secret));
        File.Delete(secret);

        env.Ports.Service = env.Service;
        var second = env.Moteur.Executer(env.Demande("serveur"));
        Assert.False(second.Ok);
        Assert.Equal("codeCabinetIllisible", second.Motif);
        Assert.Null(second.CodeCabinet);
        Assert.True(env.Acl.SecretsVerrouilles);
    }

    [Fact]
    public void Secrets_reverrouilles_apres_reessai_en_echec()
    {
        using var env = new EnvInstall();
        env.Ecoute.Tcp = true;
        env.Ecoute.Udp = true;
        env.Canal.Ok = false;
        var resultat = env.Moteur.Executer(env.Demande("serveur"));
        Assert.False(resultat.Ok);
        Assert.Equal("verification", resultat.Motif);
        Assert.False(string.IsNullOrWhiteSpace(resultat.CodeCabinet));
        Assert.Contains(resultat.Verification!.Points, p => p.Cle == "verif.icone");
        Assert.True(env.Acl.SecretsVerrouilles);
    }
}

internal sealed class EnvInstall : IDisposable
{
    private readonly MagasinClesEssai _cles = new();

    public EnvInstall(bool eleve = true)
    {
        Racine = Path.Combine(Path.GetTempPath(), "Vigie-inst-" + Guid.NewGuid().ToString("N"));
        Programme = Path.Combine(Racine, "prog");
        Directory.CreateDirectory(Racine);
        Directory.CreateDirectory(Programme);
        File.WriteAllText(Path.Combine(Programme, "Vigie.Service.exe"), "x");
        Elevation = new ElevationFixe(eleve);
        Ports = new PortsFixes();
        Acl = new AclMemoire();
        Service = new ServiceMemoire();
        Icone = new IconeMemoire();
        Raccourci = new RaccourciMemoire();
        PareFeu = new GestionnairePareFeuMemoire();
        Signature = new SignatureFixe { Signes = false };
        Canal = new CanalFixe();
        Ecoute = new EcouteFixe();
        Moteur = new MoteurInstallation(
            Elevation,
            Ports,
            Acl,
            Service,
            Icone,
            Raccourci,
            PareFeu,
            _cles,
            TimeProvider.System,
            magasin => new VerificationInstallation(
                Service,
                Acl,
                Signature,
                PareFeu,
                Ecoute,
                Icone,
                Canal,
                TimeProvider.System,
                estVersionDeTest: true,
                Programme,
                magasin.Racine));
    }

    public string Racine { get; }

    public string Programme { get; }

    public ElevationFixe Elevation { get; }

    public PortsFixes Ports { get; }

    public AclMemoire Acl { get; }

    public ServiceMemoire Service { get; }

    public IconeMemoire Icone { get; }

    public RaccourciMemoire Raccourci { get; }

    public GestionnairePareFeuMemoire PareFeu { get; }

    public SignatureFixe Signature { get; }

    public CanalFixe Canal { get; }

    public EcouteFixe Ecoute { get; }

    public MoteurInstallation Moteur { get; }

    public DemandeInstallation Demande(string role) => new()
    {
        Role = role,
        RoleDetecte = role,
        NomCabinet = "Lilas",
        Fuseau = "Romance Standard Time",
        NomPoste = "Accueil",
        AdresseServeur = role is "posteCabinet" or "posteADistance" ? "192.168.1.10" : null,
        DossierSauvegardeAlmapro = @"C:\Sauvegarde",
        DossierProgramme = Programme,
        RacineDonnees = Racine,
        CheminService = Path.Combine(Programme, "Vigie.Service.exe"),
        CheminTray = Path.Combine(Programme, "Vigie.Tray.exe"),
        CheminApp = Path.Combine(Programme, "Vigie.App.exe"),
        EstVersionDeTest = true,
    };

    public void Dispose()
    {
        _cles.Dispose();
        try
        {
            if (Directory.Exists(Racine))
            {
                Directory.Delete(Racine, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }
}
