using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Stockage;

public sealed class MagasinResultatsTests
{
    [Fact]
    public void Fusion_partielle_conserve_les_autres_codes()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        magasin.EnregistrerResultat(FabriqueEssai.Resultat("NET-07", Niveau.Probleme));
        magasin.EnregistrerResultat(FabriqueEssai.Resultat("ALM-01", Niveau.EnOrdre));

        magasin.EnregistrerResultats([FabriqueEssai.Resultat("ALM-01", Niveau.ASurveiller)]);

        var derniers = magasin.LireDerniersResultats("Accueil");
        Assert.Equal(2, derniers.Count);
        Assert.Equal(Niveau.ASurveiller, derniers.Single(r => r.Code == "ALM-01").Niveau);
        Assert.Equal(Niveau.Probleme, derniers.Single(r => r.Code == "NET-07").Niveau);
    }

    [Fact]
    public void Jsonl_ajoute_a_la_premiere_observation_puis_seulement_si_le_niveau_change()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        magasin.MettreAJourEtat(etat => etat.Cabinet.Fuseau = "Romance Standard Time");
        var mesure = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        magasin.EnregistrerResultat(FabriqueEssai.Resultat("NET-07", Niveau.EnOrdre, mesure));
        magasin.EnregistrerResultat(FabriqueEssai.Resultat("NET-07", Niveau.EnOrdre, mesure));
        magasin.EnregistrerResultat(FabriqueEssai.Resultat("NET-07", Niveau.Probleme, mesure));

        var lignes = magasin.LireLignesResultats("Accueil", "2026-01-15");
        Assert.Equal(2, lignes.Count);
        Assert.Equal(Niveau.EnOrdre, lignes[0].Niveau);
        Assert.Equal(Niveau.Probleme, lignes[1].Niveau);
    }

    [Fact]
    public void Jsonl_ligne_du_milieu_corrompue_est_ignoree_sans_mettre_de_cote()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        magasin.MettreAJourEtat(etat => etat.Cabinet.Fuseau = "Romance Standard Time");
        var mesure = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        magasin.EnregistrerResultat(FabriqueEssai.Resultat("NET-07", Niveau.EnOrdre, mesure));
        var fichier = Path.Combine(dossier.Racine, "resultats", "Accueil", "2026-01-15.jsonl");
        File.AppendAllText(fichier, "ceci-n-est-pas-du-json\n");
        magasin.EnregistrerResultat(FabriqueEssai.Resultat("NET-07", Niveau.Probleme, mesure));

        var lignes = magasin.LireLignesResultats("Accueil", "2026-01-15");
        Assert.Equal(2, lignes.Count);
        Assert.True(File.Exists(fichier));
        Assert.False(File.Exists(fichier + ".illisible"));
        Assert.Contains("illisible", FabriqueEssai.LireJournaux(dossier.Racine), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Jsonl_ligne_tronquee_en_fin_est_ignoree()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        magasin.MettreAJourEtat(etat => etat.Cabinet.Fuseau = "Romance Standard Time");
        var mesure = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        magasin.EnregistrerResultat(FabriqueEssai.Resultat("NET-07", Niveau.EnOrdre, mesure));
        var fichier = Path.Combine(dossier.Racine, "resultats", "Accueil", "2026-01-15.jsonl");
        File.AppendAllText(fichier, "{\"code\":\"NET-07\"");

        var lignes = magasin.LireLignesResultats("Accueil", "2026-01-15");
        Assert.Single(lignes);
        Assert.True(File.Exists(fichier));
        Assert.False(File.Exists(fichier + ".illisible"));
    }

    [Fact]
    public void Dernier_json_trop_grand_est_mis_de_cote()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        magasin.EnregistrerResultat(FabriqueEssai.Resultat());
        var chemin = Path.Combine(dossier.Racine, "resultats", "Accueil", "dernier.json");
        File.WriteAllBytes(chemin, new byte[LimitesStockage.Production.TailleMaxResultat + 1]);

        var lu = magasin.LireDernierResultat("Accueil", "NET-07");
        Assert.Equal(Niveau.NonVerifie, lu.Niveau);
        Assert.True(File.Exists(chemin + ".illisible"));
    }

    [Fact]
    public void Jsonl_trop_grand_est_mis_de_cote_a_la_lecture()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        magasin.MettreAJourEtat(etat => etat.Cabinet.Fuseau = "Romance Standard Time");
        magasin.EnregistrerResultat(FabriqueEssai.Resultat(
            mesureLe: new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero)));
        var fichier = Path.Combine(dossier.Racine, "resultats", "Accueil", "2026-01-15.jsonl");
        File.WriteAllBytes(fichier, new byte[LimitesStockage.Production.TailleMaxResultat + 1]);

        var lignes = magasin.LireLignesResultats("Accueil", "2026-01-15");
        Assert.Empty(lignes);
        Assert.True(File.Exists(fichier + ".illisible"));
    }

    [Theory]
    [InlineData("..")]
    [InlineData("../Secret")]
    [InlineData("..\\Secret")]
    [InlineData("Accueil/../Secret")]
    [InlineData("Accueil\\Secret")]
    public void Nom_de_poste_avec_traversee_est_refuse(string nomPoste)
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var resultat = FabriqueEssai.Resultat();
        resultat.NomPoste = nomPoste;

        var rendu = magasin.EnregistrerResultat(resultat);

        Assert.Equal(Niveau.NonVerifie, rendu.Niveau);
        Assert.Empty(magasin.LireDerniersResultats(nomPoste));
        Assert.False(Directory.Exists(Path.Combine(dossier.Racine, "Secret")));
        Assert.False(File.Exists(Path.Combine(dossier.Racine, "dernier.json")));
        Assert.False(CheminsStockage.NomDossierResultatValide(nomPoste));
    }

    [Fact]
    public void Fuseau_cabinet_heure_d_ete_pour_mesure_et_nom_jsonl()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        magasin.MettreAJourEtat(etat => etat.Cabinet.Fuseau = "Romance Standard Time");

        var janvier = magasin.EnregistrerResultat(FabriqueEssai.Resultat(
            "NET-07",
            Niveau.EnOrdre,
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero)));
        var juillet = magasin.EnregistrerResultat(FabriqueEssai.Resultat(
            "ALM-01",
            Niveau.EnOrdre,
            new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero)));

        Assert.Equal(TimeSpan.FromHours(1), janvier.MesureLe.Offset);
        Assert.Equal(13, janvier.MesureLe.Hour);
        Assert.Equal(TimeSpan.FromHours(2), juillet.MesureLe.Offset);
        Assert.Equal(14, juillet.MesureLe.Hour);
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "resultats", "Accueil", "2026-01-15.jsonl")));
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "resultats", "Accueil", "2026-07-15.jsonl")));
        Assert.Contains("+01:00", File.ReadAllText(Path.Combine(dossier.Racine, "resultats", "Accueil", "dernier.json")), StringComparison.Ordinal);
        Assert.Contains("+02:00", File.ReadAllText(Path.Combine(dossier.Racine, "resultats", "Accueil", "dernier.json")), StringComparison.Ordinal);
    }

    [Fact]
    public void Resultats_entrent_dans_le_budget_de_cent_megaoctets()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var avant = magasin.MesurerBudget();
        magasin.EnregistrerResultat(FabriqueEssai.Resultat());
        var apres = magasin.MesurerBudget();

        Assert.Equal(104_857_600, LimitesStockage.PlafondDonneesOctets);
        Assert.True(apres > avant);
        var dossierResultats = Path.Combine(dossier.Racine, "resultats");
        var tailleResultats = Directory.GetFiles(dossierResultats, "*", SearchOption.AllDirectories)
            .Sum(f => new FileInfo(f).Length);
        Assert.True(tailleResultats > 0);
        Assert.True(apres >= tailleResultats);
    }

    [Fact]
    public void Ecriture_refusee_si_dernier_json_depasse_un_megaoctet()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var details = new Dictionary<string, System.Text.Json.JsonElement>(StringComparer.Ordinal);
        for (var i = 0; i < 32; i++)
        {
            details["k" + i] = System.Text.Json.JsonSerializer.SerializeToElement(new string('a', 256));
        }

        ResultatStocke? dernier = null;
        for (var i = 0; i < 200; i++)
        {
            var resultat = FabriqueEssai.Resultat("C" + i, Niveau.Information);
            resultat.Details = details;
            dernier = magasin.EnregistrerResultat(resultat);
            if (dernier.Niveau == Niveau.NonVerifie)
            {
                break;
            }
        }

        Assert.NotNull(dernier);
        var chemin = Path.Combine(dossier.Racine, "resultats", "Accueil", "dernier.json");
        if (File.Exists(chemin))
        {
            Assert.True(new FileInfo(chemin).Length <= LimitesStockage.Production.TailleMaxResultat);
        }
    }
}
