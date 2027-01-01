using Vigie.Checks;
using Vigie.Checks.Tests.Almapro;
using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Tests.Reseau;

public sealed class NetControlesTests
{
    [Fact]
    public async Task Net01_public_est_probleme()
    {
        var resultat = await Executer("NET-01", FaitsReseauEssai.Base(categorie: AnalyseReseau.CategoriePublique));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
    }

    [Fact]
    public async Task Net01_prive_est_en_ordre()
    {
        var resultat = await Executer("NET-01", FaitsReseauEssai.Base());
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Net01_poste_a_distance_sans_tailscale_est_non_verifie()
    {
        var resultat = await Executer(
            "NET-01",
            FaitsReseauEssai.Base(
                role: "posteADistance",
                carteTailscaleAbsente: true,
                categorie: AnalyseReseau.CategoriePublique));
        Assert.Equal(Niveau.NonVerifie, resultat.Niveau);
        Assert.Equal("tailscale", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Net02_scm_est_non_verifie()
    {
        var resultat = await Executer("NET-02", FaitsReseauEssai.Base(accesScmEchoue: true));
        Assert.Equal(Niveau.NonVerifie, resultat.Niveau);
        Assert.Equal("scm", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Net02_service_arrete_est_probleme()
    {
        var resultat = await Executer("NET-02", FaitsReseauEssai.Base(fdResPubDemarre: false));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
    }

    [Fact]
    public async Task Net05_serveur_desactive_est_probleme()
    {
        var resultat = await Executer(
            "NET-05",
            FaitsReseauEssai.Base(role: "serveur", groupePartageActif: false));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
    }

    [Fact]
    public async Task Net05_poste_unique_desactive_est_information()
    {
        var resultat = await Executer(
            "NET-05",
            FaitsReseauEssai.Base(role: "posteUnique", groupePartageActif: false));
        Assert.Equal(Niveau.Information, resultat.Niveau);
    }

    [Fact]
    public async Task Net05_client_desactive_est_information()
    {
        var resultat = await Executer("NET-05", FaitsReseauEssai.Base(groupePartageActif: false));
        Assert.Equal(Niveau.Information, resultat.Niveau);
    }

    [Fact]
    public async Task Net06_echec_prolonge_est_probleme()
    {
        var resultat = await Executer(
            "NET-06",
            FaitsReseauEssai.Base(
                serveurJoignable: false,
                tcpMysqlOk: false,
                tcpSmbOk: false,
                echecTotalNet06: true,
                fenetreNet06Atteinte: true));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
    }

    [Fact]
    public async Task Net07_tcp_ok_meme_si_serveur_injoignable_est_en_ordre()
    {
        var resultat = await Executer(
            "NET-07",
            FaitsReseauEssai.Base(serveurJoignable: false, tcpMysqlOk: true));
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Net07_port_ferme_note_le_defaut_3306()
    {
        var resultat = await Executer(
            "NET-07",
            FaitsReseauEssai.Base(
                serveurJoignable: true,
                tcpMysqlOk: false,
                portMysql: 3306,
                portMysqlRecu: false));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal(true, resultat.Details["portDefaut"]);
        Assert.Equal(3306, resultat.Details["portMysql"]);
    }

    [Fact]
    public async Task Net08_chemin_vide_est_non_verifie()
    {
        var resultat = await Executer(
            "NET-08",
            FaitsReseauEssai.Base(cheminReseauVide: true, accesCheminReseauOk: false));
        Assert.Equal(Niveau.NonVerifie, resultat.Niveau);
        Assert.Equal("cheminVide", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Net08_echec_acces_porte_le_code_windows()
    {
        var resultat = await Executer(
            "NET-08",
            FaitsReseauEssai.Base(
                accesCheminReseauOk: false,
                codeErreurCheminReseau: "0x80070035"));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("0x80070035", resultat.Details["codeWindows"]);
        Assert.Equal("NET-04", resultat.Details["indice"]);
        Assert.False(resultat.Details.ContainsKey("message"));
    }

    [Fact]
    public async Task Net09_adresse_inconnue_est_non_verifie()
    {
        var resultat = await Executer(
            "NET-09",
            FaitsReseauEssai.Base(adresseServeur: null, adresseServeurInconnue: true));
        Assert.Equal(Niveau.NonVerifie, resultat.Niveau);
        Assert.Equal("adresseInconnue", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Net09_servername_local_est_probleme()
    {
        var resultat = await Executer(
            "NET-09",
            FaitsReseauEssai.Base(serverName: "localhost", serverNameAbsentOuLocal: true));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("local", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Net09_ok()
    {
        var resultat = await Executer("NET-09", FaitsReseauEssai.Base());
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public void Catalogue_creer_avec_reseau_ajoute_les_sept_controles()
    {
        var liste = CatalogueControles.Creer(
            FaitsEssai.Base(),
            FaitsAlmaProEssai.Base(),
            FaitsReseauEssai.Base());
        Assert.Equal(20, liste.Count);
        Assert.Equal(
            [
                "SAV-01", "SAV-02", "SAV-03", "SAV-04", "SAV-06", "SAV-11",
                "ALM-01", "ALM-02", "ALM-03", "ALM-04", "ALM-06", "ALM-07", "ALM-11",
                "NET-01", "NET-02", "NET-05", "NET-06", "NET-07", "NET-08", "NET-09",
            ],
            liste.Select(c => c.Code).ToArray());
        Assert.Empty(CatalogueControles.Tous);
        Assert.Equal(13, CatalogueControles.Creer(FaitsEssai.Base(), FaitsAlmaProEssai.Base()).Count);
    }

    private static async Task<ResultatControle> Executer(string code, FaitsReseau faits)
    {
        var controle = CatalogueControles.Creer(
                FaitsEssai.Base(),
                FaitsAlmaProEssai.Base(),
                faits)
            .Single(c => c.Code == code);
        var contexte = new ContexteExecution(
            faits.Role switch
            {
                "serveur" => RolePoste.Serveur,
                "posteUnique" => RolePoste.PosteUnique,
                "posteADistance" => RolePoste.PosteADistance,
                "posteAccesDistant" => RolePoste.PosteAccesDistant,
                _ => RolePoste.PosteCabinet,
            },
            faits.SessionOuverte,
            lanceADistance: false);
        return await new ExecuteurControles().ExecuterAsync(
            controle,
            contexte,
            CancellationToken.None);
    }
}
