using Vigie.Checks;
using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Tests.Almapro;

public sealed class AlmControlesTests
{
    [Fact]
    public async Task Alm01_ok()
    {
        var resultat = await Executer("ALM-01", FaitsAlmaProEssai.Base());
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Alm01_enumeration_en_erreur_est_non_verifie()
    {
        var resultat = await Executer(
            "ALM-01",
            FaitsAlmaProEssai.Base(enumerationServicesEchouee: true, serviceMysqlTrouve: false));
        Assert.Equal(Niveau.NonVerifie, resultat.Niveau);
        Assert.Equal("enumeration", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Alm01_aucun_service_est_probleme()
    {
        var resultat = await Executer("ALM-01", FaitsAlmaProEssai.Base(serviceMysqlTrouve: false));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("absente", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Alm01_manuel_est_a_surveiller()
    {
        var resultat = await Executer(
            "ALM-01",
            FaitsAlmaProEssai.Base(demarrageMysql: AnalyseAlmaPro.DemarrageManuel));
        Assert.Equal(Niveau.ASurveiller, resultat.Niveau);
    }

    [Fact]
    public async Task Alm01_start_pending_est_a_surveiller()
    {
        var resultat = await Executer(
            "ALM-01",
            FaitsAlmaProEssai.Base(etatMysql: AnalyseAlmaPro.EtatStartPending));
        Assert.Equal(Niveau.ASurveiller, resultat.Niveau);
        Assert.Equal("demarrage", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Alm01_sans_objet_sur_poste_cabinet()
    {
        var controle = CatalogueControles.Creer(FaitsEssai.Base(), FaitsAlmaProEssai.Base())
            .Single(c => c.Code == "ALM-01");
        var resultat = await new ExecuteurControles().ExecuterAsync(
            controle,
            new ContexteExecution(RolePoste.PosteCabinet, sessionOuverte: true, lanceADistance: false),
            CancellationToken.None);
        Assert.Equal(Niveau.SansObjet, resultat.Niveau);
    }

    [Fact]
    public async Task Alm02_ok_avec_regle()
    {
        var resultat = await Executer("ALM-02", FaitsAlmaProEssai.Base());
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Alm02_pare_feu_windows_desactive_sans_tiers_est_en_ordre()
    {
        var resultat = await Executer(
            "ALM-02",
            FaitsAlmaProEssai.Base(pareFeuWindows: false, pareFeuTiers: false, regles: []));
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
        Assert.Equal("desactive", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Alm02_seulement_pare_feu_windows_evalue_la_regle()
    {
        var resultat = await Executer(
            "ALM-02",
            FaitsAlmaProEssai.Base(pareFeuTiers: false, pareFeuWindows: true));
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
        Assert.Equal("ok", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Alm02_pare_feu_tiers_actif_est_non_verifie()
    {
        var resultat = await Executer("ALM-02", FaitsAlmaProEssai.Base(pareFeuTiers: true));
        Assert.Equal(Niveau.NonVerifie, resultat.Niveau);
        Assert.Equal("tiers", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Alm02_remote_addresses_cidr()
    {
        var resultat = await Executer(
            "ALM-02",
            FaitsAlmaProEssai.Base(regles: [FaitsAlmaProEssai.RegleOk(adresses: "192.168.1.0/24")]));
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Alm02_remote_addresses_plage()
    {
        var resultat = await Executer(
            "ALM-02",
            FaitsAlmaProEssai.Base(regles: [FaitsAlmaProEssai.RegleOk(adresses: "192.168.1.0-192.168.1.255")]));
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Alm02_programme_mysqld_ports_etoile()
    {
        var resultat = await Executer(
            "ALM-02",
            FaitsAlmaProEssai.Base(regles:
            [
                FaitsAlmaProEssai.RegleOk(
                    ports: "*",
                    programme: @"C:\Program Files\MySQL\MySQL Server 5.0\bin\mysqld-nt.exe"),
            ]));
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Alm03_ignore_partage_special_c()
    {
        var faits = FaitsAlmaProEssai.Base(partages:
        [
            new PartageFaits
            {
                Nom = "C$",
                Chemin = @"C:\",
                Special = true,
                Droits = FaitsAlmaProEssai.DroitsOk(),
            },
            new PartageFaits
            {
                Nom = "almapro",
                Chemin = @"C:\almapro",
                Droits = FaitsAlmaProEssai.DroitsOk(),
            },
        ]);
        var resultat = await Executer("ALM-03", faits);
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
        Assert.Equal("almapro", resultat.Details["nom"]);
    }

    [Fact]
    public async Task Alm03_deny_smb_tout_le_monde_est_probleme()
    {
        AnalyseAlmaPro.EvaluerDacl(
            [
                new AceFaits
                {
                    Sid = AnalyseAlmaPro.SidToutLeMonde,
                    Masque = AnalyseAlmaPro.MasqueChangePartage,
                    Refuse = false,
                },
                new AceFaits
                {
                    Sid = AnalyseAlmaPro.SidToutLeMonde,
                    Masque = AnalyseAlmaPro.MasqueChangePartage,
                    Refuse = true,
                },
            ],
            AnalyseAlmaPro.MasqueChangePartage,
            out var allowEveryone,
            out var allowUsers,
            out var denyEveryone,
            out var denyUsers);
        Assert.True(denyEveryone);
        Assert.True(denyUsers);

        var droits = new DroitsDossierFaits
        {
            DescripteurLu = true,
            AutoriseToutLeMonde = allowEveryone,
            AutoriseUtilisateurs = allowUsers,
            RefuseToutLeMonde = denyEveryone,
            RefuseUtilisateurs = denyUsers,
        };
        var faits = FaitsAlmaProEssai.Base(partages:
        [
            new PartageFaits { Nom = "almapro", Chemin = @"C:\almapro", Droits = droits },
        ]);
        var resultat = await Executer("ALM-03", faits);
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
    }

    [Fact]
    public async Task Alm03_ace_inherit_only_ignoree()
    {
        AnalyseAlmaPro.EvaluerDacl(
            [
                new AceFaits
                {
                    Sid = AnalyseAlmaPro.SidToutLeMonde,
                    Masque = AnalyseAlmaPro.MasqueChangePartage,
                    Refuse = true,
                    InheritOnly = true,
                },
                new AceFaits
                {
                    Sid = AnalyseAlmaPro.SidToutLeMonde,
                    Masque = AnalyseAlmaPro.MasqueChangePartage,
                    Refuse = false,
                },
            ],
            AnalyseAlmaPro.MasqueChangePartage,
            out var allowEveryone,
            out _,
            out var denyEveryone,
            out var denyUsers);
        Assert.True(allowEveryone);
        Assert.False(denyEveryone);
        Assert.False(denyUsers);

        var droits = new DroitsDossierFaits
        {
            DescripteurLu = true,
            AutoriseToutLeMonde = true,
        };
        var resultat = await Executer("ALM-03", FaitsAlmaProEssai.Base(droitsAlmapro: droits));
        Assert.Equal(Niveau.EnOrdre, resultat.Niveau);
    }

    [Fact]
    public async Task Alm04_chemin_med_unc_local_absent_est_probleme()
    {
        var resultat = await Executer(
            "ALM-04",
            FaitsAlmaProEssai.Base(cheminMedUncLocalAbsent: true, dossierBdmedPresent: false));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("absent", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Alm06_detection_sans_fuite_de_chemin()
    {
        var faits = FaitsAlmaProEssai.Base(detections:
        [
            new DetectionDefenderFaits
            {
                NomMenace = "Trojan:Win32/Essai",
                DateDetection = new DateTimeOffset(2026, 12, 20, 8, 0, 0, TimeSpan.Zero),
                SousAlmapro = true,
            },
        ]);
        var resultat = await Executer("ALM-06", faits);
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("quarantaine", resultat.Details["cas"]);
        Assert.Equal("Trojan:Win32/Essai", resultat.Details["menace"]);
        var dump = string.Join(" ", resultat.Details.Select(p => p.Key + "=" + p.Value));
        Assert.DoesNotContain(@"C:\almapro", dump, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("AlmaProV4", dump, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("file:_", dump, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Alm06_interroge_defender_meme_sans_programme()
    {
        var faits = FaitsAlmaProEssai.Base(
            almaProV4Present: false,
            detections:
            [
                new DetectionDefenderFaits
                {
                    NomMenace = "Trojan:Win32/Essai",
                    SousAlmapro = true,
                },
            ]);
        var resultat = await Executer("ALM-06", faits);
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("quarantaine", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Alm07_toujours_information()
    {
        var resultat = await Executer("ALM-07", FaitsAlmaProEssai.Base());
        Assert.Equal(Niveau.Information, resultat.Niveau);
    }

    [Fact]
    public async Task Alm11_aucun_wdvm_est_probleme()
    {
        var resultat = await Executer(
            "ALM-11",
            FaitsAlmaProEssai.Base(aucunWdVm: true, famille: null));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
        Assert.Equal("famille", resultat.Details["cas"]);
    }

    [Fact]
    public async Task Alm11_fileversion_vide_est_probleme()
    {
        var resultat = await Executer(
            "ALM-11",
            FaitsAlmaProEssai.Base(versionsIncoherentes: true));
        Assert.Equal(Niveau.Probleme, resultat.Niveau);
    }

    [Fact]
    public void Catalogue_creer_avec_almapro_ajoute_les_sept_controles()
    {
        var liste = CatalogueControles.Creer(FaitsEssai.Base(), FaitsAlmaProEssai.Base());
        Assert.Equal(13, liste.Count);
        Assert.Equal(
            ["SAV-01", "SAV-02", "SAV-03", "SAV-04", "SAV-06", "SAV-11", "ALM-01", "ALM-02", "ALM-03", "ALM-04", "ALM-06", "ALM-07", "ALM-11"],
            liste.Select(c => c.Code).ToArray());
        Assert.Empty(CatalogueControles.Tous);
    }

    private static async Task<ResultatControle> Executer(string code, FaitsAlmaPro faits)
    {
        var controle = CatalogueControles.Creer(FaitsEssai.Base(), faits).Single(c => c.Code == code);
        return await controle.ExecuterAsync(CancellationToken.None);
    }
}
