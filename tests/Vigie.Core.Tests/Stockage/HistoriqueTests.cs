using System.Text;
using System.Text.Json;
using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Stockage;

public sealed class HistoriqueTests
{
    [Fact]
    public void Ligne_nominale_est_lue()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        Assert.True(magasin.AjouterHistorique(FabriqueEssai.Ligne()));

        var lignes = magasin.LireHistorique();
        Assert.Single(lignes);
        Assert.Equal("net.set_private", lignes[0].Action);
        Assert.Equal("fait", lignes[0].Resultat);
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "historique", "2026-12.jsonl")));
    }

    [Fact]
    public void Premier_evenement_du_mois_cree_le_fichier()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        Assert.False(File.Exists(Path.Combine(dossier.Racine, "historique", "2026-12.jsonl")));
        Assert.True(magasin.AjouterHistorique(FabriqueEssai.Ligne()));
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "historique", "2026-12.jsonl")));
    }

    [Fact]
    public void Ligne_tronquee_en_fin_de_fichier_est_ignoree()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        Assert.True(magasin.AjouterHistorique(FabriqueEssai.Ligne("net.set_private")));
        Assert.True(magasin.AjouterHistorique(FabriqueEssai.Ligne("time.sync")));
        var fichier = Path.Combine(dossier.Racine, "historique", "2026-12.jsonl");
        File.AppendAllText(fichier, "{\"heure\":\"2026-12-21T09:00:00+04:00\",\"nomPoste\":\"Accueil\"");

        var lignes = magasin.LireHistorique();
        Assert.Equal(2, lignes.Count);
        Assert.Equal("net.set_private", lignes[0].Action);
        Assert.Equal("time.sync", lignes[1].Action);
    }

    [Fact]
    public void Ligne_du_milieu_illisible_est_ignoree_et_notee_sans_mettre_le_fichier_de_cote()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        Assert.True(magasin.AjouterHistorique(FabriqueEssai.Ligne("net.set_private")));
        var fichier = Path.Combine(dossier.Racine, "historique", "2026-12.jsonl");
        File.AppendAllText(fichier, "ceci-n-est-pas-du-json\n");
        Assert.True(magasin.AjouterHistorique(FabriqueEssai.Ligne("time.sync")));

        var lignes = magasin.LireHistorique();
        Assert.Equal(2, lignes.Count);
        Assert.True(File.Exists(fichier));
        Assert.False(File.Exists(fichier + ".illisible"));
        Assert.Contains("illisible", FabriqueEssai.LireJournaux(dossier.Racine), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Ligne_avec_secret_est_refusee_a_l_ecriture()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var ligne = FabriqueEssai.Ligne();
        ligne.EtatAvant = JsonSerializer.SerializeToElement(new { motDePasse = "secret-interdit" });

        Assert.False(magasin.AjouterHistorique(ligne));
        Assert.Empty(magasin.LireHistorique());
        Assert.DoesNotContain("secret-interdit", FabriqueEssai.LireJournaux(dossier.Racine), StringComparison.Ordinal);
    }

    [Fact]
    public void Ligne_avec_phrase_de_recherche_est_refusee()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var ligne = FabriqueEssai.Ligne();
        ligne.EtatAvant = JsonSerializer.SerializeToElement(new { phraseRecherche = "texte tape" });

        Assert.False(magasin.AjouterHistorique(ligne));
        Assert.Empty(magasin.LireHistorique());
    }

    [Fact]
    public void Ajout_historique_impossible_conserve_les_lignes_deja_ecrites()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        Assert.True(magasin.AjouterHistorique(FabriqueEssai.Ligne("net.set_private")));
        var fichier = Path.Combine(dossier.Racine, "historique", "2026-12.jsonl");
        var avant = File.ReadAllText(fichier);

        using (new FileStream(fichier, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.False(magasin.AjouterHistorique(FabriqueEssai.Ligne("time.sync")));
        }

        Assert.Equal(avant, File.ReadAllText(fichier));
        Assert.Single(magasin.LireHistorique());
        Assert.Contains("Ajout d'historique impossible", FabriqueEssai.LireJournaux(dossier.Racine), StringComparison.Ordinal);
    }

    [Fact]
    public void Historique_de_plus_de_douze_mois_est_efface_au_moment_calme_meme_sous_le_budget()
    {
        using var dossier = new DossierEssai();
        var horloge = new HorlogeFixe(new DateTimeOffset(2026, 12, 21, 8, 0, 0, TimeSpan.Zero));
        var magasin = dossier.Ouvrir(horloge: horloge);
        Directory.CreateDirectory(Path.Combine(dossier.Racine, "historique"));
        var ancien = Path.Combine(dossier.Racine, "historique", "2025-11.jsonl");
        var recent = Path.Combine(dossier.Racine, "historique", "2026-01.jsonl");
        File.WriteAllText(ancien, JsonSerializer.Serialize(FabriqueEssai.Ligne()) + "\n", Encoding.UTF8);
        File.WriteAllText(recent, JsonSerializer.Serialize(FabriqueEssai.Ligne()) + "\n", Encoding.UTF8);

        magasin.ControlerMomentCalme();

        Assert.False(File.Exists(ancien));
        Assert.True(File.Exists(recent));
    }
}
