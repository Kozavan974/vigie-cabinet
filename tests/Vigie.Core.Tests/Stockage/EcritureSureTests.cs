using System.Text;
using System.Text.Json;
using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Stockage;

public sealed class EcritureSureTests
{
    [Fact]
    public void Racine_par_defaut_se_termine_par_Vigie()
    {
        Assert.EndsWith("Vigie", MagasinVigie.RacineParDefaut, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Ecriture_nominale_de_etat_json_relit_le_meme_contenu()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var etat = magasin.Etat;
        etat.NomPoste = "Accueil";
        etat.Role = "posteCabinet";

        Assert.True(magasin.EcrireEtat(etat));

        var relu = dossier.Ouvrir();
        Assert.Equal("Accueil", relu.Etat.NomPoste);
        Assert.Equal("posteCabinet", relu.Etat.Role);
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "etat.json")));
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "etat.json.bak")));
        Assert.False(File.Exists(Path.Combine(dossier.Racine, "etat.json.vigie-tmp")));
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(dossier.Racine, "etat.json")));
        Assert.Equal("Accueil", document.RootElement.GetProperty("nomPoste").GetString());
    }

    [Fact]
    public void Temporaire_orphelin_est_supprime_au_demarrage_et_jamais_charge()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var etat = magasin.Etat;
        etat.NomPoste = "Accueil";
        Assert.True(magasin.EcrireEtat(etat));

        var temporaire = Path.Combine(dossier.Racine, "etat.json.vigie-tmp");
        File.WriteAllText(temporaire, """{"schema":1,"role":"serveur","nomPoste":"Intrus"}""");

        var relu = dossier.Ouvrir();
        Assert.False(File.Exists(temporaire));
        Assert.Equal("Accueil", relu.Etat.NomPoste);
        Assert.NotEqual("Intrus", relu.Etat.NomPoste);
    }

    [Fact]
    public void Coupure_apres_temporaire_conserve_ancien_etat_complet()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var etat = magasin.Etat;
        etat.NomPoste = "Accueil";
        Assert.True(magasin.EcrireEtat(etat));
        var avant = File.ReadAllText(Path.Combine(dossier.Racine, "etat.json"));

        File.WriteAllText(Path.Combine(dossier.Racine, "etat.json.vigie-tmp"), """{"schema":1,"nomPoste":"Nouveau"}""");

        var relu = dossier.Ouvrir();
        Assert.Equal(avant, File.ReadAllText(Path.Combine(dossier.Racine, "etat.json")));
        Assert.Equal("Accueil", relu.Etat.NomPoste);
        Assert.False(File.Exists(Path.Combine(dossier.Racine, "etat.json.vigie-tmp")));
    }

    [Fact]
    public void Etat_illisible_est_repris_depuis_la_copie_bak()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var etat = magasin.Etat;
        etat.NomPoste = "Accueil";
        Assert.True(magasin.EcrireEtat(etat));
        etat.NomPoste = "Bureau";
        Assert.True(magasin.EcrireEtat(etat));

        File.WriteAllText(Path.Combine(dossier.Racine, "etat.json"), "{ tronque");

        var relu = dossier.Ouvrir();
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "etat.json.illisible")));
        Assert.Equal("Accueil", relu.Etat.NomPoste);
        Assert.Contains("illisible", FabriqueEssai.LireJournaux(dossier.Racine), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Etat_corrompu_sans_bak_reprend_les_valeurs_par_defaut_sans_planter()
    {
        using var dossier = new DossierEssai();
        dossier.Ouvrir();
        File.WriteAllBytes(Path.Combine(dossier.Racine, "etat.json"), [0xFF, 0xFE, 0x00]);
        File.Delete(Path.Combine(dossier.Racine, "etat.json.bak"));

        var relu = dossier.Ouvrir();
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "etat.json.illisible")));
        Assert.Equal("posteCabinet", relu.Etat.Role);
        Assert.Equal(1, relu.Etat.Schema);
    }

    [Fact]
    public void Etat_hors_schema_est_mis_de_cote()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var json = File.ReadAllText(Path.Combine(dossier.Racine, "etat.json"));
        File.WriteAllText(
            Path.Combine(dossier.Racine, "etat.json"),
            json.Replace("\"role\": \"posteCabinet\"", "\"role\": \"inconnu\"", StringComparison.Ordinal));

        var relu = dossier.Ouvrir();
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "etat.json.illisible")));
        Assert.Equal("posteCabinet", relu.Etat.Role);
        _ = magasin;
    }

    [Fact]
    public void Secret_en_clair_dans_etat_json_est_refuse_et_jamais_journalise()
    {
        using var dossier = new DossierEssai();
        dossier.Ouvrir();
        const string secret = "valeur-secrete-xyz";
        var json = File.ReadAllText(Path.Combine(dossier.Racine, "etat.json"));
        File.WriteAllText(
            Path.Combine(dossier.Racine, "etat.json"),
            json.TrimEnd().TrimEnd('}') + ",\"motDePasse\":\"" + secret + "\"}");

        var relu = dossier.Ouvrir();
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "etat.json.illisible")));
        Assert.DoesNotContain(secret, FabriqueEssai.LireJournaux(dossier.Racine), StringComparison.Ordinal);
        Assert.Equal("posteCabinet", relu.Etat.Role);
    }

    [Fact]
    public void Ecriture_etat_impossible_conserve_ancien_fichier_et_note_l_echec()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var etat = magasin.Etat;
        etat.NomPoste = "Accueil";
        Assert.True(magasin.EcrireEtat(etat));
        var chemin = Path.Combine(dossier.Racine, "etat.json");
        var avant = File.ReadAllText(chemin);
        File.SetAttributes(chemin, FileAttributes.ReadOnly);
        try
        {
            etat.NomPoste = "Bureau";
            Assert.False(magasin.EcrireEtat(etat));
            Assert.Equal(avant, File.ReadAllText(chemin));
            Assert.False(File.Exists(chemin + ".vigie-tmp"));
            Assert.Contains("Ecriture impossible", FabriqueEssai.LireJournaux(dossier.Racine), StringComparison.Ordinal);
        }
        finally
        {
            File.SetAttributes(chemin, FileAttributes.Normal);
        }
    }

    [Fact]
    public void Registre_illisible_est_mis_de_cote_et_reprend_bak_ou_vide()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var registre = new RegistreRapports
        {
            Rapports =
            [
                new EntreeRapport
                {
                    Identifiant = "VG-20261221-090000-LILAS7F3A",
                    EmpreinteHtml = new string('a', 64),
                    Heure = new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.FromHours(4)),
                    Portee = "cePoste",
                    Formats = ["html"],
                    NomPoste = "Accueil",
                },
            ],
        };
        Assert.True(magasin.EcrireRegistre(registre));
        Assert.True(magasin.EcrireRegistre(registre));
        File.WriteAllText(Path.Combine(dossier.Racine, "rapports-registre.json"), "pas-du-json");

        var relu = dossier.Ouvrir();
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "rapports-registre.json.illisible")));
        Assert.Single(relu.Registre.Rapports);
        Assert.Equal("VG-20261221-090000-LILAS7F3A", relu.Registre.Rapports[0].Identifiant);
    }
}
