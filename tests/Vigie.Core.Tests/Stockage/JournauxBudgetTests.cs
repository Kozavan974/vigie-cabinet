using System.Text;
using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Stockage;

public sealed class JournauxBudgetTests
{
    [Fact]
    public void Unites_binaires_de_production()
    {
        Assert.Equal(1_048_576, LimitesStockage.OctetsParMo);
        Assert.Equal(104_857_600, LimitesStockage.PlafondDonneesOctets);
        Assert.Equal(94_371_840, LimitesStockage.Production.SeuilOctets);
        Assert.Equal(1_048_576, LimitesStockage.Production.TailleFichierJournal);
        Assert.Equal(10_485_760, LimitesStockage.Production.PlafondJournaux);
    }

    [Fact]
    public void Journal_tourne_a_un_megaoctet()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var message = new string('a', 50_000);
        for (var i = 0; i < 30; i++)
        {
            magasin.Journal.Noter(message);
        }

        var fichiers = Directory.GetFiles(Path.Combine(dossier.Racine, "journaux"));
        Assert.True(fichiers.Length >= 2);
        Assert.All(fichiers, f => Assert.True(new FileInfo(f).Length <= LimitesStockage.OctetsParMo));
    }

    [Fact]
    public void Journaux_ne_depassent_pas_dix_megaoctets()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var message = new string('b', 80_000);
        for (var i = 0; i < 160; i++)
        {
            magasin.Journal.Noter(message);
        }

        Assert.True(magasin.Journal.TailleTotale() <= 10 * LimitesStockage.OctetsParMo);
        Assert.True(Directory.GetFiles(Path.Combine(dossier.Racine, "journaux")).Length <= 11);
    }

    [Fact]
    public void Journal_n_ecrit_pas_un_secret()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        magasin.Journal.Noter("password=secret-journal");
        var texte = FabriqueEssai.LireJournaux(dossier.Racine);
        Assert.DoesNotContain("secret-journal", texte, StringComparison.Ordinal);
        Assert.Contains("Evenement technique.", texte, StringComparison.Ordinal);
    }

    [Fact]
    public void Sous_le_seuil_aucun_effacement()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir(FabriqueEssai.LimitesReduites());
        var resultat = magasin.ControlerBudget();
        Assert.False(resultat.SeuilAtteint);
        Assert.Empty(resultat.Effacements);
        Assert.False(resultat.InformationPlafond);
    }

    [Fact]
    public void Seuil_atteint_efface_d_abord_les_journaux_les_plus_anciens()
    {
        using var dossier = new DossierEssai();
        var limites = FabriqueEssai.LimitesReduites(20_000);
        var magasin = dossier.Ouvrir(limites);
        var journaux = Path.Combine(dossier.Racine, "journaux");
        Directory.CreateDirectory(journaux);
        var ancien = Path.Combine(journaux, "journal-ancien.log");
        var recent = Path.Combine(journaux, "journal-recent.log");
        File.WriteAllBytes(ancien, new byte[12_000]);
        File.WriteAllBytes(recent, new byte[12_000]);
        File.SetLastWriteTimeUtc(ancien, DateTime.UtcNow.AddHours(-2));
        File.SetLastWriteTimeUtc(recent, DateTime.UtcNow.AddHours(-1));
        Assert.True(magasin.EnregistrerCopie("a.ini", Encoding.UTF8.GetBytes("x=1")));
        Assert.True(magasin.EnregistrerCopie("a.ini", Encoding.UTF8.GetBytes("x=2")));

        var resultat = magasin.ControlerBudget();

        Assert.True(resultat.SeuilAtteint);
        Assert.Contains("journal", resultat.Effacements);
        Assert.False(File.Exists(ancien));
        Assert.Equal(2, magasin.VersionsCopie("a.ini").Count);
    }

    [Fact]
    public void Journaux_au_minimum_passent_aux_copies_en_gardant_la_plus_recente()
    {
        using var dossier = new DossierEssai();
        var horloge = new HorlogeFixe(new DateTimeOffset(2026, 12, 21, 8, 0, 0, TimeSpan.Zero));
        var magasin = dossier.Ouvrir(FabriqueEssai.LimitesReduites(8_000), horloge);
        for (var i = 0; i < 4; i++)
        {
            Assert.True(magasin.EnregistrerCopie("gros.ini", Encoding.UTF8.GetBytes(new string('c', 3_000))));
            horloge.Avancer(TimeSpan.FromSeconds(1));
        }

        var avant = magasin.VersionsCopie("gros.ini");
        Assert.True(avant.Count >= 2);
        var plusRecente = avant[^1];

        var resultat = magasin.ControlerBudget();

        Assert.True(resultat.SeuilAtteint);
        Assert.Contains("copie", resultat.Effacements);
        Assert.True(File.Exists(plusRecente));
        Assert.Contains(plusRecente, magasin.VersionsCopie("gros.ini"));
    }

    [Fact]
    public void Resultats_de_plus_de_trente_jours_partent_apres_journaux_et_copies()
    {
        using var dossier = new DossierEssai();
        var horloge = new HorlogeFixe(new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero));
        var magasin = dossier.Ouvrir(FabriqueEssai.LimitesReduites(12_000), horloge);
        magasin.EnregistrerResultat(FabriqueEssai.Resultat(mesureLe: new DateTimeOffset(2026, 11, 1, 9, 0, 0, TimeSpan.FromHours(4))));
        var ancien = Path.Combine(dossier.Racine, "resultats", "Accueil", "2026-11-01.jsonl");
        Assert.True(File.Exists(ancien));
        File.WriteAllBytes(ancien, new byte[10_000]);
        magasin.EnregistrerResultat(FabriqueEssai.Resultat(
            code: "ALM-01",
            mesureLe: new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.FromHours(4))));
        var recent = Path.Combine(dossier.Racine, "resultats", "Accueil", "2026-12-20.jsonl");
        Assert.True(File.Exists(recent));

        var resultat = magasin.ControlerBudget();

        Assert.True(resultat.SeuilAtteint);
        Assert.False(File.Exists(ancien));
        Assert.True(File.Exists(recent));
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "resultats", "Accueil", "dernier.json")));
    }

    [Fact]
    public void Resultats_de_moins_de_trente_jours_restent_tant_que_l_ordre_n_est_pas_epuise()
    {
        using var dossier = new DossierEssai();
        var horloge = new HorlogeFixe(new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero));
        var magasin = dossier.Ouvrir(FabriqueEssai.LimitesReduites(30_000), horloge);
        magasin.EnregistrerResultat(FabriqueEssai.Resultat(
            mesureLe: new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.FromHours(4))));
        var recent = Path.Combine(dossier.Racine, "resultats", "Accueil", "2026-12-10.jsonl");
        File.WriteAllBytes(recent, new byte[4_000]);
        var journaux = Path.Combine(dossier.Racine, "journaux");
        File.WriteAllBytes(Path.Combine(journaux, "journal-vieux.log"), new byte[20_000]);

        var resultat = magasin.ControlerBudget();

        Assert.True(resultat.SeuilAtteint);
        Assert.True(File.Exists(recent));
        Assert.False(resultat.InformationPlafond);
    }

    [Fact]
    public void Plafond_encore_depasse_ne_garde_que_dernier_json_et_signale_information()
    {
        using var dossier = new DossierEssai();
        var horloge = new HorlogeFixe(new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero));
        var magasin = dossier.Ouvrir(FabriqueEssai.LimitesReduites(6_000), horloge);
        magasin.EnregistrerResultat(FabriqueEssai.Resultat(
            mesureLe: new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.FromHours(4))));
        var date = Path.Combine(dossier.Racine, "resultats", "Accueil", "2026-12-20.jsonl");
        File.WriteAllBytes(date, new byte[8_000]);
        Assert.True(magasin.AjouterHistorique(FabriqueEssai.Ligne()));
        var historique = Path.Combine(dossier.Racine, "historique", "2026-12.jsonl");
        File.AppendAllText(historique, new string('h', 4_000));

        var resultat = magasin.ControlerBudget();

        Assert.True(resultat.InformationPlafond);
        Assert.Equal(Niveau.Information, resultat.NiveauSignale);
        Assert.False(File.Exists(date));
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "resultats", "Accueil", "dernier.json")));
        Assert.True(File.Exists(historique));
    }

    [Fact]
    public void Historique_de_douze_mois_n_est_jamais_efface_pour_faire_de_la_place()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir(FabriqueEssai.LimitesReduites(8_000));
        Assert.True(magasin.AjouterHistorique(FabriqueEssai.Ligne()));
        var historique = Path.Combine(dossier.Racine, "historique", "2026-12.jsonl");
        File.WriteAllBytes(historique, new byte[10_000]);

        var resultat = magasin.ControlerBudget();

        Assert.True(File.Exists(historique));
        Assert.True(resultat.SeuilAtteint);
        Assert.True(resultat.InformationPlafond);
    }

    [Fact]
    public void Ecriture_d_historique_declenche_le_controle_du_budget()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir(FabriqueEssai.LimitesReduites(12_000));
        var journal = Path.Combine(dossier.Racine, "journaux", "journal-plein.log");
        File.WriteAllBytes(journal, new byte[12_000]);

        Assert.True(magasin.AjouterHistorique(FabriqueEssai.Ligne()));

        Assert.False(File.Exists(journal));
    }

    [Fact]
    public void Moment_calme_controle_aussi_le_budget()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir(FabriqueEssai.LimitesReduites(12_000));
        var journal = Path.Combine(dossier.Racine, "journaux", "journal-plein.log");
        File.WriteAllBytes(journal, new byte[12_000]);

        magasin.ControlerMomentCalme();

        Assert.False(File.Exists(journal));
    }

    [Fact]
    public void Rapports_registre_n_entre_pas_dans_le_budget()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir(FabriqueEssai.LimitesReduites(20_000));
        var avant = magasin.MesurerBudget();
        File.WriteAllBytes(Path.Combine(dossier.Racine, "rapports-registre.json"), new byte[15_000]);
        Assert.Equal(avant, magasin.MesurerBudget());
        var resultat = magasin.ControlerBudget();
        Assert.False(resultat.SeuilAtteint);
    }
}
