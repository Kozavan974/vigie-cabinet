using System.Text;
using Vigie.Core.Almapro;

namespace Vigie.Core.Tests.Almapro;

public sealed class LecteurFichiersAlmaProEchecsTests
{
    private readonly LecteurFichiersAlmaPro _lecteur = new();

    [Fact]
    public void Absent_distinct_d_illisible()
    {
        var absent = _lecteur.LireAlmaver(Path.Combine(Path.GetTempPath(), "vigie-absent-" + Guid.NewGuid() + ".ini"));
        Assert.Equal(StatutLecture.Absent, absent.Statut);
        Assert.Null(absent.Motif);

        var dossier = Path.Combine(Path.GetTempPath(), "vigie-dossier-" + Guid.NewGuid());
        Directory.CreateDirectory(dossier);
        try
        {
            var illisible = _lecteur.LireAlmaver(dossier);
            Assert.Equal(StatutLecture.Illisible, illisible.Statut);
            Assert.NotEqual(StatutLecture.Absent, illisible.Statut);
        }
        finally
        {
            Directory.Delete(dossier);
        }
    }

    [Fact]
    public void Fichier_verrouille()
    {
        var chemin = Path.Combine(Path.GetTempPath(), "vigie-verrou-" + Guid.NewGuid() + ".ini");
        File.WriteAllText(chemin, "[ALMAPRO]\r\nVERSION=4.4.1.3\r\n");
        try
        {
            using var verrou = new FileStream(chemin, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            var lecture = _lecteur.LireAlmaver(chemin);
            Assert.Equal(StatutLecture.Illisible, lecture.Statut);
            Assert.Equal(MotifLecture.Verrouille, lecture.Motif);
        }
        finally
        {
            File.Delete(chemin);
        }
    }

    [Fact]
    public void Bom_utf8_lf_et_derniere_ligne()
    {
        var chemin = Path.Combine(Path.GetTempPath(), "vigie-bom-" + Guid.NewGuid() + ".ini");
        var octets = new byte[] { 0xEF, 0xBB, 0xBF }
            .Concat(Encoding.UTF8.GetBytes("[ALMAPRO]\nVERSION=4.4.1.3"))
            .ToArray();
        File.WriteAllBytes(chemin, octets);
        try
        {
            var lecture = _lecteur.LireAlmaver(chemin);
            Assert.Equal("4.4.1.3", lecture.Valeur!.Version);
        }
        finally
        {
            File.Delete(chemin);
        }
    }

    [Fact]
    public void Ini_trop_gros()
    {
        var chemin = Path.Combine(Path.GetTempPath(), "vigie-gros-" + Guid.NewGuid() + ".ini");
        File.WriteAllBytes(chemin, new byte[65_537]);
        try
        {
            var lecture = _lecteur.LireAlmaver(chemin);
            Assert.Equal(MotifLecture.TropGros, lecture.Motif);
        }
        finally
        {
            File.Delete(chemin);
        }
    }

    [Fact]
    public void Medicalprojet_repli()
    {
        var dossier = Path.Combine(Path.GetTempPath(), "vigie-repli-" + Guid.NewGuid());
        Directory.CreateDirectory(dossier);
        File.WriteAllText(Path.Combine(dossier, "medicalprojet.ini"), "[ALMAPRO]\r\nVERSION=4.4.0.9\r\n");
        try
        {
            var lecture = new LecteurMedicalProject(adressesLocales: () => [], nomMachine: () => "POSTE")
                .LireDepuisDossierWindows(dossier);
            Assert.True(lecture.NomDeRepli);
            Assert.Equal("4.4.0.9", lecture.Version);
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void MyIni_diese_tiret_guillemets()
    {
        var chemin = Path.Combine(Path.GetTempPath(), "vigie-my-" + Guid.NewGuid() + ".ini");
        File.WriteAllText(
            chemin,
            "# commentaire\r\n[mysqld]\r\nport=3307\r\nbind-address=\"127.0.0.1\"\r\ndatadir=\"c:/mysql/data/\"\r\n");
        try
        {
            var lecture = _lecteur.LireMyIni(chemin);
            Assert.Equal("3307", lecture.Valeur!.Port);
            Assert.Equal("127.0.0.1", lecture.Valeur.BindAddress);
            Assert.Equal(@"c:\mysql\data\", lecture.Valeur.DataDir);
        }
        finally
        {
            File.Delete(chemin);
        }
    }

    [Fact]
    public void Cle_double_intra_section_pas_inter_sections()
    {
        var chemin = Path.Combine(Path.GetTempPath(), "vigie-double-" + Guid.NewGuid() + ".ini");
        File.WriteAllText(
            chemin,
            "[ALMAPRO]\r\nVERSION=1.0.0.0\r\nVERSION=9.9.9.9\r\n[AUTRE]\r\nVERSION=2.0.0.0\r\nSECRET=x\r\nSECRET=y\r\n");
        try
        {
            var lecture = _lecteur.LireAlmaver(chemin);
            Assert.Equal("1.0.0.0", lecture.Valeur!.Version);
            Assert.True(lecture.CleEnDouble);
            var json = System.Text.Json.JsonSerializer.Serialize(lecture);
            Assert.DoesNotContain("SECRET", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("9.9.9.9", json, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(chemin);
        }
    }

    [Fact]
    public void ConfigXml_dtd_et_trop_gros_et_secrets()
    {
        var dtd = Path.Combine(Path.GetTempPath(), "vigie-dtd-" + Guid.NewGuid() + ".xml");
        File.WriteAllText(dtd, "<!DOCTYPE config [<!ENTITY x \"y\">]><config><ntp><server>&x;</server></ntp></config>");
        var gros = Path.Combine(Path.GetTempPath(), "vigie-xmlgros-" + Guid.NewGuid() + ".xml");
        File.WriteAllBytes(gros, Encoding.UTF8.GetBytes("<config>" + new string('a', 65_530) + "</config>"));
        var secrets = Path.Combine(Path.GetTempPath(), "vigie-sec-" + Guid.NewGuid() + ".xml");
        File.WriteAllText(
            secrets,
            "<config><proxy><server>p</server><port>1</port><login>SECRETLOGIN</login><password>SECRETPASS</password></proxy><psc><client_secret>PSCSECRET</client_secret></psc><ntp><server>n</server><port>123</port></ntp></config>");
        try
        {
            var lectureDtd = _lecteur.LireConfigXml(dtd);
            Assert.Equal(StatutLecture.Illisible, lectureDtd.Statut);
            Assert.Equal(MotifLecture.DtdInterdite, lectureDtd.Motif);

            var lectureGros = _lecteur.LireConfigXml(gros);
            Assert.Equal(MotifLecture.TropGros, lectureGros.Motif);

            var lectureSecrets = _lecteur.LireConfigXml(secrets);
            Assert.True(lectureSecrets.EstLu);
            Assert.Equal("p", lectureSecrets.Valeur!.ProxyServer);
            Assert.Equal("n", lectureSecrets.Valeur.NtpServer);
            var json = System.Text.Json.JsonSerializer.Serialize(lectureSecrets.Valeur);
            Assert.DoesNotContain("SECRETLOGIN", json, StringComparison.Ordinal);
            Assert.DoesNotContain("SECRETPASS", json, StringComparison.Ordinal);
            Assert.DoesNotContain("PSCSECRET", json, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(dtd);
            File.Delete(gros);
            File.Delete(secrets);
        }
    }

    [Fact]
    public void Uninstall_trop_gros()
    {
        var chemin = Path.Combine(Path.GetTempPath(), "vigie-unigros-" + Guid.NewGuid() + ".ini");
        var octets = new byte[5_242_881];
        var debut = Encoding.ASCII.GetBytes("Q0,\"C:\\almapro\\AlmaProV4.exe\",0\r\n");
        debut.CopyTo(octets, 0);
        File.WriteAllBytes(chemin, octets);
        try
        {
            var lecture = _lecteur.LireUninstall(chemin, @"C:\almapro");
            Assert.Equal(StatutLecture.Illisible, lecture.Statut);
            Assert.Equal(MotifLecture.TropGros, lecture.Motif);
            Assert.Null(lecture.Valeur);
        }
        finally
        {
            File.Delete(chemin);
        }
    }

    [Fact]
    public void ApiLec_format_non_vu()
    {
        var chemin = Path.Combine(Path.GetTempPath(), "api_lec.ini");
        File.WriteAllText(chemin, "CLE=VALEUR\r\n");
        try
        {
            var lecture = _lecteur.LireApiLec(chemin);
            Assert.Equal(StatutLecture.Refuse, lecture.Statut);
            Assert.Equal(MotifLecture.FormatNonVu, lecture.Motif);
            Assert.Null(lecture.Valeur);
        }
        finally
        {
            File.Delete(chemin);
        }
    }

    [Fact]
    public void Version_invalide_sauvegarde_sans_exception()
    {
        var chemin = Path.Combine(Path.GetTempPath(), "vigie-ver-" + Guid.NewGuid() + ".txt");
        File.WriteAllText(chemin, "Date de sauvegarde : 99/99/9999\r\nVersion AlmaPro : 4.4.0.9\r\n");
        try
        {
            var lecture = _lecteur.LireVersionSauvegarde(chemin);
            Assert.True(lecture.EstLu);
            Assert.Null(lecture.Valeur!.DateSauvegarde);
            Assert.Equal("4.4.0.9", lecture.Valeur.VersionAlmaPro);
        }
        finally
        {
            File.Delete(chemin);
        }
    }
}
