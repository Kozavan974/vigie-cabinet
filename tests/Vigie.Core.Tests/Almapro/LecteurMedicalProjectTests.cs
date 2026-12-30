using System.Net;
using Vigie.Core.Almapro;

namespace Vigie.Core.Tests.Almapro;

public sealed class LecteurMedicalProjectTests
{
    [Fact]
    public void Serveur_reel_sans_chemin_base_ici_et_sauvegarde()
    {
        var lecture = Lire("reel-serveur-4.4.0.9", "MedicalProject.ini");
        Assert.True(lecture.FichierPresent);
        Assert.Equal("4.4.0.9", lecture.Version);
        Assert.Null(lecture.ServerName);
        Assert.True(lecture.BaseIci);
        Assert.Equal(@"C:\Users\utilisateur\Desktop\Sauvegarde", lecture.CheminSauvegarde);
    }

    [Fact]
    public void Client_tailscale_reel()
    {
        var lecture = Lire("reel-4.4.1.3", "MedicalProject.ini");
        Assert.Equal("100.64.12.34", lecture.ServerName);
        Assert.False(lecture.BaseIci);
        Assert.True(lecture.AdresseTailscale);
        Assert.True(lecture.RepAlmaproPartage);
        Assert.Null(lecture.CheminSauvegarde);
    }

    [Fact]
    public void Client_lan_synthetique()
    {
        var lecture = Lire("synthetiques", "MedicalProject-cabinet-lan.ini");
        Assert.Equal("192.168.1.10", lecture.ServerName);
        Assert.True(lecture.AdressePrivee);
        Assert.False(lecture.BaseIci);
    }

    [Fact]
    public void Cle_double_garde_la_premiere()
    {
        var lecture = Lire("synthetiques", "MedicalProject-cle-double.ini");
        Assert.Equal("192.168.1.10", lecture.ServerName);
        Assert.True(lecture.CleServerNameEnDouble);
    }

    [Fact]
    public void Ansi_casse_insensible()
    {
        var lecture = Lire("synthetiques", "MedicalProject-ansi-casse.ini");
        Assert.Equal("4.4.0.9", lecture.Version);
        Assert.Equal("SERVEUR-CAB", lecture.ServerName);
        Assert.True(lecture.NomAResoudre);
        Assert.True(lecture.RepAlmaproPartage);
    }

    [Fact]
    public void Tronque_lit_servername()
    {
        var lecture = Lire("synthetiques", "MedicalProject-tronque.ini");
        Assert.Equal("192.168.1.1", lecture.ServerName);
    }

    [Fact]
    public void Poste_unique_synthetique_base_ici()
    {
        var lecture = Lire("synthetiques", "MedicalProject-poste-unique.ini");
        Assert.True(lecture.BaseIci);
        Assert.Null(lecture.ServerName);
    }

    [Fact]
    public void Adresse_publique_rfc5737()
    {
        var lecture = Lire("synthetiques", "MedicalProject-adresse-publique.ini");
        Assert.Equal("203.0.113.10", lecture.ServerName);
        Assert.True(lecture.AdressePublique);
        Assert.False(lecture.BaseIci);
    }

    [Fact]
    public void Cles_hors_liste_absentes_du_resultat()
    {
        var lecture = Lire("reel-4.4.1.3", "MedicalProject.ini");
        var json = System.Text.Json.JsonSerializer.Serialize(lecture);
        Assert.DoesNotContain("PREFERENCE", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("USERNAME", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("FILTRE_ATCD", json, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(@"\\100.64.12.34\almapro", lecture.CheminReseau);
        Assert.Equal("C", lecture.NomPartageDisqueServeur);
        Assert.True(lecture.RepBdmedPartage);
        Assert.False(lecture.ReconnexionAutomatique);
        Assert.Null(lecture.NiveauErreur);
    }

    [Fact]
    public void Fichier_absent()
    {
        var lecteur = new LecteurMedicalProject(new ResolveurFixe([]), () => [], () => "POSTE");
        var lecture = lecteur.LireFichier(Path.Combine(Path.GetTempPath(), "vigie-absent-" + Guid.NewGuid() + ".ini"));
        Assert.False(lecture.FichierPresent);
    }

    private static LectureMedicalProject Lire(params string[] parties)
    {
        var chemin = Path.Combine([RacineFixtures(), .. parties]);
        var lecteur = new LecteurMedicalProject(
            new ResolveurFixe([]),
            () => [IPAddress.Parse("192.168.1.50")],
            () => "POSTE-CLIENT");
        return lecteur.LireFichier(chemin);
    }

    internal static string RacineFixtures()
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier is not null)
        {
            var candidat = Path.Combine(dossier.FullName, "tests", "fixtures", "almapro");
            if (Directory.Exists(candidat))
            {
                return candidat;
            }

            dossier = dossier.Parent;
        }

        throw new DirectoryNotFoundException("fixtures almapro");
    }

    private sealed class ResolveurFixe : IResolveurNom
    {
        private readonly IReadOnlyList<IPAddress> _adresses;

        public ResolveurFixe(IReadOnlyList<IPAddress> adresses) => _adresses = adresses;

        public IReadOnlyList<IPAddress> Resoudre(string nom, TimeSpan delai) => _adresses;
    }
}
