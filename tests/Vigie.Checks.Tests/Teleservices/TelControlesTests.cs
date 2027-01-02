using Vigie.Checks;
using Vigie.Checks.Tests.Almapro;
using Vigie.Checks.Tests.Reseau;
using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Tests.Teleservices;

public sealed class TelControlesTests
{
    [Fact]
    public async Task Tel01_ping_ok()
    {
        var resultat = await Executer("TEL-01", FaitsTeleservicesEssai.Base());
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Tel01_sortie_bloquee_et_parefeu_actif_est_parefeu()
    {
        var resultat = await Executer(
            "TEL-01",
            FaitsTeleservicesEssai.Base(pingOk: false, essaisPing: 3, sortieBloquee: true, pareFeuActif: true));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("parefeu", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Tel01_block_mais_parefeu_desactive_n_est_pas_parefeu()
    {
        var faits = FaitsTeleservicesEssai.Base(
            pingOk: false,
            essaisPing: 3,
            pareFeuActif: false,
            sortieBloquee: AnalyseTeleservices.SortieBloqueeParPareFeu(false, AnalyseTeleservices.ActionPareFeuBloquer),
            serveurJoignable: true);
        var resultat = await Executer("TEL-01", faits);
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("box", resultat.Details["cas"]);
        Assert.NotEqual("parefeu", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Tel01_block_parefeu_desactive_sans_serveur_est_coupe()
    {
        var faits = FaitsTeleservicesEssai.Base(
            pingOk: false,
            essaisPing: 3,
            pareFeuActif: false,
            sortieBloquee: false,
            serveurJoignable: false);
        var resultat = await Executer("TEL-01", faits);
        Assert.Equal("coupe", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Tel01_tests_internet_desactives_sans_objet()
    {
        var resultat = await Executer("TEL-01", FaitsTeleservicesEssai.Base(testsInternet: false, pingOk: false));
        Assert.Equal(Niveau.SansObjet, resultat.Niveau);
    }

    [Fact]
    public async Task Tel02_serveur_vide_sans_changement_de_version_est_vide()
    {
        var resultat = await Executer(
            "TEL-02",
            FaitsTeleservicesEssai.Base(
                ntpServer: "",
                sntpOk: false,
                dernierServeurHeureNtp: "re.pool.ntp.org",
                versionAlmaproChangee: false));
        Assert.Equal(Niveau.ASurveiller, resultat.Niveau);
        Assert.Equal("vide", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Tel02_efface_seulement_si_version_changee_et_dernier_nom()
    {
        var resultat = await Executer(
            "TEL-02",
            FaitsTeleservicesEssai.Base(
                ntpServer: "",
                sntpOk: false,
                dernierServeurHeureNtp: "re.pool.ntp.org",
                versionAlmaproChangee: true));
        Assert.Equal(Niveau.ASurveiller, resultat.Niveau);
        Assert.Equal("efface", resultat.Details["cas"]);
        Assert.Equal("re.pool.ntp.org", resultat.Details["ancien"]);
    }

    [Fact]
    public async Task Tel02_port_invalide_est_probleme()
    {
        var resultat = await Executer(
            "TEL-02",
            FaitsTeleservicesEssai.Base(ntpPortTexte: "abc", portHeureInvalide: true, ntpPort: 0, sntpOk: false));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("port", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Tel02_port_personnalise_et_sntp_ok()
    {
        var resultat = await Executer(
            "TEL-02",
            FaitsTeleservicesEssai.Base(ntpPortTexte: "1234", ntpPort: 1234, sntpOk: true));
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
        Assert.Equal(1234, resultat.Details["port"]);
    }

    [Fact]
    public async Task Tel02_sntp_invalide_est_probleme()
    {
        var resultat = await Executer("TEL-02", FaitsTeleservicesEssai.Base(sntpOk: false));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("muet", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Tel02_tests_internet_desactives_sans_objet()
    {
        var resultat = await Executer("TEL-02", FaitsTeleservicesEssai.Base(testsInternet: false, sntpOk: false));
        Assert.Equal(Niveau.SansObjet, resultat.Niveau);
    }

    [Fact]
    public async Task Tel02_fuseau_metropole_sans_objet()
    {
        var resultat = await Executer("TEL-02", FaitsTeleservicesEssai.Base(regionFuseau: null));
        Assert.Equal(Niveau.SansObjet, resultat.Niveau);
    }

    [Fact]
    public async Task Tel03_440_est_trop_ancienne()
    {
        var resultat = await Executer(
            "TEL-03",
            FaitsTeleservicesEssai.Base(versionAlmaver: "4.4.0", versionMedicalProject: "4.4.0"));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
    }

    [Fact]
    public async Task Tel03_4409_est_en_ordre()
    {
        var resultat = await Executer(
            "TEL-03",
            FaitsTeleservicesEssai.Base(versionAlmaver: "4.4.0.9", versionMedicalProject: "4.4.0.9"));
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Tel03_44010_est_en_ordre()
    {
        var resultat = await Executer(
            "TEL-03",
            FaitsTeleservicesEssai.Base(versionAlmaver: "4.4.0.10", versionMedicalProject: "4.4.0.10"));
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Tel03_reference_manquante_est_non_verifie()
    {
        var resultat = await Executer("TEL-03", FaitsTeleservicesEssai.Base(almaproMinForApCV: null));
        Assert.Equal(Niveau.NonVerifie, resultat.Niveau);
        Assert.Equal("reference", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Tel03_evalue_meme_si_tests_internet_desactives()
    {
        var resultat = await Executer(
            "TEL-03",
            FaitsTeleservicesEssai.Base(testsInternet: false, versionAlmaver: "4.4.0"));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
    }

    [Fact]
    public void Catalogue_creer_avec_teleservices_ajoute_trois_controles()
    {
        var liste = CatalogueControles.Creer(
            FaitsEssai.Base(),
            FaitsAlmaProEssai.Base(),
            FaitsReseauEssai.Base(),
            FaitsTeleservicesEssai.Base());
        Assert.Equal(23, liste.Count);
        Assert.Equal(
            ["TEL-01", "TEL-02", "TEL-03"],
            liste.Select(c => c.Code).TakeLast(3).ToArray());
        Assert.Equal(20, CatalogueControles.Creer(FaitsEssai.Base(), FaitsAlmaProEssai.Base(), FaitsReseauEssai.Base()).Count);
        Assert.Empty(CatalogueControles.Tous);
    }

    private static async Task<ResultatControle> Executer(string code, FaitsTeleservices faits)
    {
        var controle = CatalogueControles.Creer(
                FaitsEssai.Base(),
                FaitsAlmaProEssai.Base(),
                FaitsReseauEssai.Base(),
                faits)
            .Single(c => c.Code == code);
        return await new ExecuteurControles().ExecuterAsync(
            controle,
            ContexteExecution.Defaut,
            CancellationToken.None);
    }
}
