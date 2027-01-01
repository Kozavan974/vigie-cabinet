using System.Net;
using System.Text;
using Vigie.Core.Almapro;
using Vigie.Core.Faits;
using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Faits;

public sealed class CollecteurFaitsReseauTests
{
    [Fact]
    public void Net06_fenetre_se_reinitialise_quand_une_sonde_revient()
    {
        using var dossier = DossierMedical("192.168.1.10");
        var horloge = new HorlogeEssai(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var tcp = new TcpEssai { Mysql = false, Smb = false };
        var presence = new PresenceEssai { Joignable = false };
        var collecteur = Creer(horloge, tcp, presence, adresse: "192.168.1.10", dossier: dossier.Chemin);

        var premier = collecteur.Lire();
        Assert.True(premier.EchecTotalNet06);
        Assert.False(premier.FenetreNet06Atteinte);

        horloge.Avancer(TimeSpan.FromSeconds(91));
        var prolonge = collecteur.Lire();
        Assert.True(prolonge.FenetreNet06Atteinte);

        tcp.Mysql = true;
        horloge.Avancer(TimeSpan.FromSeconds(21));
        var revenu = collecteur.Lire();
        Assert.False(revenu.EchecTotalNet06);
        Assert.False(revenu.FenetreNet06Atteinte);

        tcp.Mysql = false;
        horloge.Avancer(TimeSpan.FromSeconds(21));
        var apres = collecteur.Lire();
        Assert.True(apres.EchecTotalNet06);
        Assert.False(apres.FenetreNet06Atteinte);
    }

    [Fact]
    public void Net09_nom_resolu_vers_la_meme_adresse_n_est_pas_different()
    {
        using var dossier = DossierMedical("SERVEUR-CAB");
        var horloge = new HorlogeEssai(DateTimeOffset.UtcNow);
        var resolveur = new ResolveurEssai();
        resolveur.Ajouter("SERVEUR-CAB", IPAddress.Parse("192.168.1.10"));
        var collecteur = Creer(
            horloge,
            new TcpEssai(),
            new PresenceEssai { Joignable = true },
            adresse: "192.168.1.10",
            resolveur: resolveur,
            dossier: dossier.Chemin);

        var faits = collecteur.Lire();
        Assert.False(faits.AdresseDifferente);
        Assert.False(faits.ServerNameAbsentOuLocal);
        Assert.False(faits.AdresseServeurInconnue);
    }

    [Fact]
    public void Net09_adresse_serveur_inconnue_sans_fausse_ancienne_adresse()
    {
        using var dossier = DossierMedical("192.168.1.10");
        var collecteur = Creer(
            new HorlogeEssai(DateTimeOffset.UtcNow),
            new TcpEssai(),
            new PresenceEssai(),
            adresse: null,
            dossier: dossier.Chemin);

        var faits = collecteur.Lire();
        Assert.True(faits.AdresseServeurInconnue);
        Assert.False(faits.AdresseDifferente);
        Assert.False(faits.ServerNameAbsentOuLocal);
    }

    [Fact]
    public void Port_mysql_client_defaut_si_non_recu()
    {
        using var dossier = DossierMedical("192.168.1.10");
        var collecteur = Creer(
            new HorlogeEssai(DateTimeOffset.UtcNow),
            new TcpEssai(),
            new PresenceEssai { Joignable = true },
            adresse: "192.168.1.10",
            dossier: dossier.Chemin);
        var faits = collecteur.Lire();
        Assert.Equal(3306, faits.PortMysql);
        Assert.False(faits.PortMysqlRecu);
    }

    private static CollecteurFaitsReseau Creer(
        TimeProvider horloge,
        TcpEssai tcp,
        PresenceEssai presence,
        string? adresse,
        string dossier,
        IResolveurNom? resolveur = null)
    {
        var etat = new EtatPoste
        {
            Role = "posteCabinet",
            Appairage = { AdresseServeur = adresse },
        };
        var reso = resolveur ?? new ResolveurEssai();
        return new CollecteurFaitsReseau(
            new CartesEssai(),
            new ProfilEssai(),
            new GroupesEssai(),
            new ServicesEssai(),
            tcp,
            presence,
            new VirtEssai(),
            new SessionEssai(),
            () => etat,
            () => true,
            resolveur: reso,
            medical: new LecteurMedicalProject(resolveur: reso),
            nomMachine: () => "POSTE-CAB",
            dossierWindows: () => dossier,
            horloge: horloge);
    }

    private static DossierTemp DossierMedical(string serverName)
    {
        var chemin = Path.Combine(Path.GetTempPath(), "vigie-net-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(chemin);
        var contenu = "[CHEMIN]\r\nSERVERNAME=" + serverName + "\r\nCHEMIN_RESEAU=\\\\" + serverName + "\\almapro\r\n";
        File.WriteAllText(Path.Combine(chemin, "MedicalProject.ini"), contenu, Encoding.ASCII);
        return new DossierTemp(chemin);
    }

    private sealed class DossierTemp : IDisposable
    {
        public DossierTemp(string chemin) => Chemin = chemin;

        public string Chemin { get; }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Chemin, recursive: true);
            }
            catch (Exception)
            {
            }
        }
    }

    private sealed class CartesEssai : ISondeCarteReseau
    {
        public LectureCarteReseau LireRouteParDefaut() => Carte();

        public LectureCarteReseau LireRouteVers(IPAddress destination) => Carte();

        public LectureCarteReseau LireCarteTailscale() => new();

        private static LectureCarteReseau Carte() => new()
        {
            Trouvee = true,
            Connectee = true,
            IfIndex = 12,
        };
    }

    private sealed class ProfilEssai : ISondeProfilConnexion
    {
        public LectureProfilConnexion Lire(uint ifIndex) => new()
        {
            Trouve = true,
            NetworkCategory = AnalyseReseau.CategoriePrivee,
        };
    }

    private sealed class GroupesEssai : ISondeGroupesPareFeu
    {
        public LectureGroupesPareFeu Lire(int masqueProfil) => new()
        {
            DecouverteActive = true,
            PartageActif = true,
        };
    }

    private sealed class ServicesEssai : ISondeServicesDecouverte
    {
        public LectureServicesDecouverte Lire() => new()
        {
            FdResPubPresent = true,
            FdResPubDemarre = true,
            SsdpSrvPresent = true,
            SsdpSrvDemarre = true,
        };
    }

    private sealed class TcpEssai : ISondeTcp
    {
        public bool Mysql { get; set; } = true;

        public bool Smb { get; set; } = true;

        public LectureSondeTcp Sonder(string hote, int port) => new()
        {
            Reussi = port == 445 ? Smb : Mysql,
        };
    }

    private sealed class PresenceEssai : ISondePresenceVigie
    {
        public bool Joignable { get; set; } = true;

        public bool ServeurJoignable => Joignable;
    }

    private sealed class VirtEssai : ISondeVirtualisationAlmaPro
    {
        public LectureVirtualisation Lire() => new();
    }

    private sealed class SessionEssai : ISondeSessionControle
    {
        public LectureSessionNet08 LireNet08() => new()
        {
            Repondu = true,
            AccesCheminReseauOk = true,
            AccesCheminMedOk = true,
        };

        public LectureSessionNet09 LireNet09() => new() { Repondu = true };
    }

    private sealed class ResolveurEssai : IResolveurNom
    {
        private readonly Dictionary<string, IPAddress> _noms = new(StringComparer.OrdinalIgnoreCase);

        public void Ajouter(string nom, IPAddress adresse) => _noms[nom] = adresse;

        public IReadOnlyList<IPAddress> Resoudre(string nom, TimeSpan delai) =>
            _noms.TryGetValue(nom, out var ip) ? [ip] : [];
    }
}
