using Vigie.Checks;
using Vigie.Checks.Sauvegarde;
using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Tests.Sauvegarde;

public sealed class SavControlesTests
{
    private static readonly DateTimeOffset Maintenant =
        new(2026, 12, 21, 10, 0, 0, TimeSpan.FromHours(4));

    [Fact]
    public async Task Sav01_ok_quand_sauvegarde_du_jour()
    {
        var faits = FaitsEssai.Base(joursOuverture: 0, joursCalendaires: 0);
        var resultat = await Executer("SAV-01", faits);
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Sav01_probleme_apres_trois_jours_ouverture()
    {
        var faits = FaitsEssai.Base(joursOuverture: 3, joursCalendaires: 5);
        var resultat = await Executer("SAV-01", faits);
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
    }

    [Fact]
    public async Task Sav01_serveur_dedie_zero_jour_ouverture_apres_14_jours_pas_en_ordre()
    {
        var faits = FaitsEssai.Base(
            joursOuverture: 0,
            joursCalendaires: 20,
            joursObserves: 0,
            debut: DateOnly.FromDateTime(Maintenant.DateTime).AddDays(-20));
        var resultat = await Executer("SAV-01", faits);
        Assert.NotEqual(Niveau.EnOrdre, resultat.Niveau);
        Assert.Equal(Niveau.ASurveiller, resultat.Niveau);
    }

    [Fact]
    public async Task Sav01_sans_fichier_est_non_verifie()
    {
        var faits = FaitsEssai.Base(aucunFichier: true, taille: null, date: null);
        var resultat = await Executer("SAV-01", faits);
        Assert.Equal(Niveau.NonVerifie, resultat.Niveau);
        Assert.NotEqual(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Sav01_sans_fichier_mais_version_txt_sav03_non_verifie()
    {
        var faits = FaitsEssai.Base(aucunFichier: true, taille: null, versionTxt: true, joursCalendaires: 1);
        var sav01 = await Executer("SAV-01", faits);
        var sav03 = await Executer("SAV-03", faits);
        Assert.Equal(Niveau.NonVerifie, sav01.Niveau);
        Assert.NotEqual(Niveau.EnOrdre, sav01.Niveau);
        Assert.Equal(Niveau.NonVerifie, sav03.Niveau);
    }

    [Fact]
    public async Task Sav01_sans_objet_sur_poste_cabinet()
    {
        var controle = CatalogueControles.Creer(FaitsEssai.Base())[0];
        var executeur = new ExecuteurControles();
        var resultat = await executeur.ExecuterAsync(
            controle,
            new ContexteExecution(RolePoste.PosteCabinet, sessionOuverte: true, lanceADistance: false),
            CancellationToken.None);
        Assert.Equal(Niveau.SansObjet, resultat.Niveau);
    }

    [Fact]
    public async Task Sav02_ok()
    {
        var resultat = await Executer("SAV-02", FaitsEssai.Base());
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Sav02_local_absent_est_probleme()
    {
        var resultat = await Executer("SAV-02", FaitsEssai.Base(acces: AccesDossier.Absent));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
    }

    [Fact]
    public async Task Sav02_mix_local_absent_et_unc_refuse_est_probleme()
    {
        var sources = new[]
        {
            new SourceSauvegardeFaits
            {
                Chemin = @"E:\Sauvegardes",
                Origine = "cabinet",
                Acces = AccesDossier.Absent,
                EstUnc = false,
            },
            new SourceSauvegardeFaits
            {
                Chemin = @"\\NAS\sauvegardes",
                Origine = "medical",
                Acces = AccesDossier.AccesRefuse,
                EstUnc = true,
            },
        };
        var faits = FaitsEssai.Base(sources: sources);
        var resultat = await Executer("SAV-02", faits);
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
    }

    [Fact]
    public async Task Sav02_unc_refuse_seul_est_non_verifie()
    {
        var resultat = await Executer(
            "SAV-02",
            FaitsEssai.Base(acces: AccesDossier.AccesRefuse, unc: true));
        Assert.Equal(Niveau.NonVerifie, resultat.Niveau);
    }

    [Fact]
    public async Task Sav03_ok()
    {
        var resultat = await Executer("SAV-03", FaitsEssai.Base(taille: 1_000, libre: 10_000));
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Sav03_probleme_sous_une_sauvegarde()
    {
        var resultat = await Executer("SAV-03", FaitsEssai.Base(taille: 5_000, libre: 1_000));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
    }

    [Fact]
    public async Task Sav04_probleme_sans_fichier()
    {
        var resultat = await Executer("SAV-04", FaitsEssai.Base(aucunFichier: true, taille: null));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
    }

    [Fact]
    public async Task Sav04_ok()
    {
        var resultat = await Executer("SAV-04", FaitsEssai.Base());
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Sav04_abrege_users_hors_poste()
    {
        var faits = FaitsEssai.Base(horsPoste: true);
        var avecUsers = new FaitsSauvegarde
        {
            Maintenant = faits.Maintenant,
            FuseauId = faits.FuseauId,
            SourcesAnnoncees = faits.SourcesAnnoncees,
            DossiersDetectes = [@"C:\Users\marie\Desktop\Sauvegarde"],
            AucunFichierSauvegarde = true,
            HorsPoste = true,
        };
        var resultat = await Executer("SAV-04", avecUsers);
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        var dossiers = Assert.IsType<List<object?>>(resultat.Details["dossiers"]);
        Assert.Contains(@"C:\Users\…\Desktop\Sauvegarde", dossiers.Cast<string>());
    }

    [Fact]
    public async Task Sav06_ok_disques_distincts()
    {
        var resultat = await Executer("SAV-06", FaitsEssai.Base(disquesSvg: [1], disquesDonnees: [0]));
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Sav06_meme_disque_est_probleme()
    {
        var resultat = await Executer("SAV-06", FaitsEssai.Base(disquesSvg: [0], disquesDonnees: [0]));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("meme_disque", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Sav06_datadir_illisible_et_onedrive_est_probleme()
    {
        var faits = FaitsEssai.Base(
            disquesSvg: [1],
            disquesDonneesInconnus: true,
            cloud: "OneDrive",
            noteMyIni: "datadir illisible");
        var resultat = await Executer("SAV-06", faits);
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("cloud", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Sav11_ok()
    {
        var resultat = await Executer("SAV-11", FaitsEssai.Base());
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Sav11_absent_est_a_surveiller()
    {
        var resultat = await Executer("SAV-11", FaitsEssai.Base(modulePresent: false, moduleProcessus: false));
        Assert.Equal(Niveau.ASurveiller, resultat.Niveau);
        Assert.Equal("absent", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Sav11_inscrit_arrete_session_ouverte_est_probleme_arrete()
    {
        var faits = FaitsEssai.Base(
            modulePresent: true,
            moduleProcessus: false,
            inscrit: true,
            session: true);
        var resultat = await Executer("SAV-11", faits);
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("arrete", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Sav11_inscrit_arrete_sans_session_est_personne_connecte()
    {
        var faits = FaitsEssai.Base(
            modulePresent: true,
            moduleProcessus: false,
            inscrit: true,
            session: false);
        var resultat = await Executer("SAV-11", faits);
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("personne_connecte", resultat.Details["cas"]);
    }

    [Fact]
    public void Catalogue_creer_expose_les_six_controles()
    {
        var liste = CatalogueControles.Creer(FaitsEssai.Base());
        Assert.Equal(6, liste.Count);
        Assert.Empty(CatalogueControles.Tous);
        Assert.Equal(
            ["SAV-01", "SAV-02", "SAV-03", "SAV-04", "SAV-06", "SAV-11"],
            liste.Select(c => c.Code).ToArray());
    }

    private static async Task<ResultatControle> Executer(string code, FaitsSauvegarde faits)
    {
        var controle = CatalogueControles.Creer(faits).Single(c => c.Code == code);
        return await controle.ExecuterAsync(CancellationToken.None);
    }
}
