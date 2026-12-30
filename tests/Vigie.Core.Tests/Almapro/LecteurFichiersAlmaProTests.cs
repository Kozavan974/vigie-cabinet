using System.Text;
using System.Text.Json;
using Vigie.Core.Almapro;

namespace Vigie.Core.Tests.Almapro;

public sealed class LecteurFichiersAlmaProTests
{
    private readonly LecteurFichiersAlmaPro _lecteur = new();

    [Fact]
    public void Almaver_reel()
    {
        var lecture = _lecteur.LireAlmaver(RacineFixtures.FichierAlmapro("reel-4.4.1.3", "almaver.ini"));
        Assert.True(lecture.EstLu);
        Assert.Equal("4.4.1.3", lecture.Valeur!.Version);
    }

    [Fact]
    public void Almaver_ecart_synthetique()
    {
        var lecture = _lecteur.LireAlmaver(RacineFixtures.FichierAlmapro("synthetiques", "almaver-ecart.ini"));
        Assert.Equal("4.4.0.9", lecture.Valeur!.Version);
    }

    [Fact]
    public void Annuaire_reel()
    {
        var lecture = _lecteur.LireAnnuaire(RacineFixtures.FichierAlmapro("reel-4.4.1.3", "annuaire.ini"));
        Assert.Equal("20250626", lecture.Valeur!.DateMaj);
        Assert.Equal("30", lecture.Valeur.PeriodeMajJour);
    }

    [Fact]
    public void Annuaire_a_jour_et_date_invalide()
    {
        var aJour = _lecteur.LireAnnuaire(RacineFixtures.FichierAlmapro("synthetiques", "annuaire-a-jour.ini"));
        Assert.Equal("20261120", aJour.Valeur!.DateMaj);
        var invalide = _lecteur.LireAnnuaire(RacineFixtures.FichierAlmapro("synthetiques", "annuaire-date-invalide.ini"));
        Assert.Equal("20251399", invalide.Valeur!.DateMaj);
    }

    [Fact]
    public void Dmpconnect_params_sans_fin_de_ligne()
    {
        var lecture = _lecteur.LireDmpConnectParams(
            RacineFixtures.FichierAlmapro("reel-4.4.1.3", "dmpconnect_params.ini"),
            @"C:\almapro");
        Assert.Equal(@".\TraceDMP", lecture.Valeur!.DmpFrameDumpPath);
        Assert.Equal(@"C:\almapro\TraceDMP", lecture.Valeur.DossierResolu);
        Assert.Equal(MotifLecture.CheminInterdit, _lecteur.RefuserChemin(@"C:\almapro\TraceDMP\echange.xml"));
    }

    [Fact]
    public void ParamPrescription_casse_extension()
    {
        var lecture = _lecteur.LireParamPrescription(
            RacineFixtures.FichierAlmapro("reel-4.4.1.3", "paramprescription.INI"));
        Assert.Equal(@"\\100.64.12.34\BDMED\", lecture.Valeur!.CheminMed);
    }

    [Fact]
    public void ConfigXml_reel_sans_secrets()
    {
        var lecture = _lecteur.LireConfigXml(
            RacineFixtures.FichierAlmapro("reel-4.4.1.3", "config.xml"),
            @"C:\almapro");
        Assert.True(lecture.EstLu);
        Assert.Equal("", lecture.Valeur!.NtpServer);
        Assert.Equal("", lecture.Valeur.NtpPort);
        Assert.Equal("1", lecture.Valeur.ServiceLogLevel);
        Assert.Equal("0", lecture.Valeur.DmpConnectLogLevel);
        Assert.Equal("TransactionJS", lecture.Valeur.TransactionDumpDirectory);
        Assert.Equal("", lecture.Valeur.ProxyServer);
        Assert.Equal("", lecture.Valeur.ProxyPort);
        var json = JsonSerializer.Serialize(lecture.Valeur);
        Assert.DoesNotContain("login", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("psc", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("client_secret", json, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(MotifLecture.CheminInterdit, _lecteur.RefuserChemin(@"C:\almapro\TransactionJS\trame.xml"));
    }

    [Fact]
    public void MyIni_reel()
    {
        var lecture = _lecteur.LireMyIni(RacineFixtures.FichierAlmapro("reel-4.4.1.3", "my.ini"));
        Assert.Equal("3306", lecture.Valeur!.Port);
        Assert.Equal(@"c:\Program Files\MySQL\MySQL Server 5.0\Data\", lecture.Valeur.DataDir);
        Assert.Null(lecture.Valeur.BindAddress);
        var json = JsonSerializer.Serialize(lecture.Valeur);
        Assert.DoesNotContain("basedir", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("max_connections", json, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(
            MotifLecture.CheminInterdit,
            _lecteur.RefuserChemin(@"c:\Program Files\MySQL\MySQL Server 5.0\Data\ibdata1"));
    }

    [Fact]
    public void Versinfo_quatre_fichiers()
    {
        AssertVersinfo("JSON.versinfo", "DmpConnect-JSON", "1.8.14", "ae56ad92c1f0");
        AssertVersinfo("JSON-DMPC.versinfo", "dmp-connect", "3.16.3", "2347d698ff15");
        AssertVersinfo("JSON-MSS.versinfo", "MssConnect", "1.7.26", "d9c6e86c7705");
        AssertVersinfo("JSON-MSS-DMPC.versinfo", "dmp-connect", "3.16.3", "2347d698ff15");
    }

    [Fact]
    public void Sedica_reel()
    {
        var lecture = _lecteur.LireSedica(RacineFixtures.FichierAlmapro("reel-4.4.1.3", "sedica.ini"));
        Assert.Equal("2", lecture.Valeur!.NbLecteur);
        Assert.Equal("NORMAL", lecture.Valeur.Mode);
        Assert.Equal(2, lecture.Valeur.Lecteurs.Count);
        Assert.Equal("SEDGAPSS", lecture.Valeur.Lecteurs[0].TypeLecteur);
        Assert.Equal("1", lecture.Valeur.Lecteurs[0].NumCoupleur);
        Assert.Equal("TRANSPA1", lecture.Valeur.Lecteurs[0].NomRessource);
        Assert.Equal("2", lecture.Valeur.Lecteurs[1].NumCoupleur);
        Assert.Equal("TRANSPA2", lecture.Valeur.Lecteurs[1].NomRessource);
    }

    [Fact]
    public void Galss_ancien_pss_com1()
    {
        var lecture = _lecteur.LireGalss(RacineFixtures.FichierGalss("galss-ancien-pss-com1.ini"));
        Assert.Equal("1", lecture.Valeur!.NbCanaux);
        Assert.Single(lecture.Valeur.Protocoles);
        Assert.Equal("PSSINW32.DLL", lecture.Valeur.Protocoles[0].NomLib);
        Assert.Single(lecture.Valeur.Canaux);
        Assert.Equal("1", lecture.Valeur.Canaux[0].TCanal);
        Assert.Equal("1", lecture.Valeur.Canaux[0].Index);
        Assert.Equal("9600,1,8,0,0", lecture.Valeur.Canaux[0].Caracteristiques);
        Assert.Equal(3, lecture.Valeur.Lads.Count);
        Assert.Equal("CPS", lecture.Valeur.Lads[0].NomLad);
        Assert.Equal("Vitale", lecture.Valeur.Lads[1].NomLad);
        Assert.Equal(["TRANSPA1", "Cley"], lecture.Valeur.Lads[1].Alias);
        Assert.Equal("Log_SV", lecture.Valeur.Lads[2].NomLad);
        Assert.Equal(["TRANSPA2"], lecture.Valeur.Lads[2].Alias);
        var json = JsonSerializer.Serialize(lecture.Valeur);
        Assert.DoesNotContain("DirEXE", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("TConnexion", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AlmaParams_fonction_essai()
    {
        var lecture = _lecteur.LireAlmaParams(RacineFixtures.FichierAlmapro("reel-4.4.1.3", "alma_params.ini"));
        Assert.Single(lecture.Valeur!.FonctionsActives);
        Assert.Equal("PARAMS_PRESCRIPTION", lecture.Valeur.FonctionsActives[0].Section);
        Assert.Equal("CONVERSION_POSOS_BCB", lecture.Valeur.FonctionsActives[0].Cle);
    }

    [Fact]
    public void Uninstall_reel_filtre_strict()
    {
        var lecture = _lecteur.LireUninstall(
            RacineFixtures.FichierAlmapro("reel-4.4.1.3", "uninstall.ini"),
            @"c:\almapro");
        Assert.True(lecture.EstLu);
        var fichiers = lecture.Valeur!.FichiersReference;
        Assert.Contains(fichiers, f => f.EndsWith("AlmaProV4.exe", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(fichiers, f => f.EndsWith("dmp-connect.dll", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(fichiers, f => f.EndsWith("mssconnect.dll", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(fichiers, f => f.EndsWith("wd300msql64.DLL", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(
            lecture.Valeur.CheminsMyIni,
            c => c.Equals(@"C:\Program Files\MySQL\MySQL Server 5.0\my.ini", StringComparison.OrdinalIgnoreCase));
        var json = JsonSerializer.Serialize(lecture.Valeur);
        Assert.DoesNotContain("exportalma", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("imageexterne", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(@"C:\Users\", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Almapro2018", json, StringComparison.OrdinalIgnoreCase);
        foreach (var fichier in fichiers)
        {
            Assert.Equal(@"c:\almapro", Path.GetDirectoryName(fichier), StringComparer.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Uninstall_dossier_termine_par_separateur()
    {
        var lecture = _lecteur.LireUninstall(
            RacineFixtures.FichierAlmapro("reel-4.4.1.3", "uninstall.ini"),
            @"c:\almapro\");
        Assert.True(lecture.EstLu);
        Assert.Contains(
            lecture.Valeur!.FichiersReference,
            f => f.EndsWith("AlmaProV4.exe", StringComparison.OrdinalIgnoreCase));
        foreach (var fichier in lecture.Valeur.FichiersReference)
        {
            Assert.Equal(Path.GetFullPath(fichier), fichier);
            Assert.Equal(@"c:\almapro", Path.GetDirectoryName(fichier), StringComparer.OrdinalIgnoreCase);
        }

        Assert.Contains(
            lecture.Valeur.CheminsMyIni,
            c => c.Equals(@"C:\Program Files\MySQL\MySQL Server 5.0\my.ini", StringComparison.OrdinalIgnoreCase));
        foreach (var cheminMyIni in lecture.Valeur.CheminsMyIni)
        {
            Assert.Equal(Path.GetFullPath(cheminMyIni), cheminMyIni);
        }
    }

    [Fact]
    public void Uninstall_windows1252_accents()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var encodage = Encoding.GetEncoding(1252);
        var dossier = Path.Combine(AppContext.BaseDirectory, "vigie-uninst-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dossier);
        var dll = Path.Combine(dossier, "révision.dll");
        var ini = Path.Combine(dossier, "uninstall.ini");
        File.WriteAllBytes(ini, encodage.GetBytes("Q0,\"" + dll + "\",0\r\n"));
        try
        {
            var lecture = _lecteur.LireUninstall(ini, dossier);
            Assert.True(lecture.EstLu);
            var attendu = Path.GetFullPath(dll);
            Assert.Contains(
                lecture.Valeur!.FichiersReference,
                f => f.Equals(attendu, StringComparison.OrdinalIgnoreCase));
            Assert.All(lecture.Valeur.FichiersReference, f => Assert.Equal(Path.GetFullPath(f), f));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void ConfigXml_commentaire_dans_valeur()
    {
        var chemin = Path.Combine(Path.GetTempPath(), "vigie-xmlcom-" + Guid.NewGuid() + ".xml");
        File.WriteAllText(
            chemin,
            "<config><ntp><server>a<!--x-->b</server><port>123</port></ntp></config>");
        try
        {
            var lecture = _lecteur.LireConfigXml(chemin);
            Assert.True(lecture.EstLu);
            Assert.Equal("ab", lecture.Valeur!.NtpServer);
            Assert.Equal("123", lecture.Valeur.NtpPort);
        }
        finally
        {
            File.Delete(chemin);
        }
    }

    [Fact]
    public void Paramalma_refuse()
    {
        var lecture = _lecteur.LireAlmaver(RacineFixtures.FichierAlmapro("reel-4.4.1.3", "paramalma.ini"));
        Assert.Equal(StatutLecture.Refuse, lecture.Statut);
        Assert.Equal(MotifLecture.CheminInterdit, lecture.Motif);
    }

    [Fact]
    public void VirtualStore_autorise()
    {
        var source = RacineFixtures.FichierAlmapro("reel-4.4.1.3", "VirtualStore-MedicalProject.ini");
        var dossier = Path.Combine(Path.GetTempPath(), "vigie-vs-" + Guid.NewGuid().ToString("N"), "VirtualStore", "Windows");
        Directory.CreateDirectory(dossier);
        var cible = Path.Combine(dossier, "MedicalProject.ini");
        File.Copy(source, cible);
        try
        {
            Assert.Null(_lecteur.RefuserChemin(cible));
            var lecture = new LecteurMedicalProject(
                resolveur: null,
                adressesLocales: () => [],
                nomMachine: () => "POSTE").LireFichier(cible);
            Assert.Equal("4.3.0", lecture.Version);
            Assert.True(lecture.BaseIci);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(Path.GetDirectoryName(dossier)!)!, recursive: true);
        }
    }

    [Fact]
    public void Version_sauvegarde_et_sauvegarde_txt()
    {
        var version = _lecteur.LireVersionSauvegarde(
            RacineFixtures.FichierAlmapro("reel-serveur-4.4.0.9", "sauvegarde-autonome", "version.txt"));
        Assert.Equal(new DateTime(2026, 12, 8), version.Valeur!.DateSauvegarde);
        Assert.Equal("4.4.0.9", version.Valeur.VersionAlmaPro);

        var chemin = RacineFixtures.FichierAlmapro("reel-serveur-4.4.0.9", "sauvegarde-autonome", "sauvegarde.txt");
        var meta = _lecteur.LireSauvegardeTxt(chemin);
        Assert.True(meta.EstLu);
        Assert.Equal(File.GetLastWriteTime(chemin), meta.Valeur!.DateModification);
        var json = JsonSerializer.Serialize(meta.Valeur);
        Assert.DoesNotContain("\n1\n", json, StringComparison.Ordinal);
    }

    [Fact]
    public void MedicalProject_synthetiques_roles()
    {
        Assert.True(File.Exists(RacineFixtures.FichierAlmapro("synthetiques", "MedicalProject-poste-unique.ini")));
        Assert.True(File.Exists(RacineFixtures.FichierAlmapro("synthetiques", "MedicalProject-adresse-publique.ini")));
        var verbeux = new LecteurMedicalProject(adressesLocales: () => [], nomMachine: () => "POSTE")
            .LireFichier(RacineFixtures.FichierAlmapro("synthetiques", "MedicalProject-verbeux.ini"));
        Assert.Equal("5", verbeux.NiveauErreur);
        var distant = new LecteurMedicalProject(adressesLocales: () => [], nomMachine: () => "POSTE")
            .LireFichier(RacineFixtures.FichierAlmapro("synthetiques", "MedicalProject-acces-distant.ini"));
        Assert.True(distant.ReconnexionAutomatique);
        var ansi = new LecteurMedicalProject(adressesLocales: () => [], nomMachine: () => "POSTE")
            .LireFichier(RacineFixtures.FichierAlmapro("synthetiques", "MedicalProject-ansi-casse.ini"));
        Assert.False(ansi.RepBdmedPartage);
        var json = JsonSerializer.Serialize(ansi);
        Assert.DoesNotContain("Hauts", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("médical", json, StringComparison.OrdinalIgnoreCase);
    }

    private void AssertVersinfo(string nom, string produit, string version, string hash)
    {
        var lecture = _lecteur.LireVersinfo(RacineFixtures.FichierAlmapro("reel-4.4.1.3", "versinfo", nom));
        Assert.Equal(produit, lecture.Valeur!.ProductName);
        Assert.Equal(version, lecture.Valeur.ProductVersion);
        Assert.Equal(hash, lecture.Valeur.ProductHash);
        Assert.Equal("x64", lecture.Valeur.ProductArchitecture);
        Assert.False(string.IsNullOrWhiteSpace(lecture.Valeur.ProductConfiguration));
    }
}
