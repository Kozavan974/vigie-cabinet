using System.Text;
using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Stockage;

public sealed class ResultatsSecretsCopiesTests
{
    [Fact]
    public void Resultat_enregistre_est_relu_depuis_dernier_json()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var enregistre = magasin.EnregistrerResultat(FabriqueEssai.Resultat(niveau: Niveau.Probleme));

        Assert.Equal(Niveau.Probleme, enregistre.Niveau);
        var lu = magasin.LireDernierResultat("Accueil", "NET-07");
        Assert.Equal(Niveau.Probleme, lu.Niveau);
        Assert.Equal("NET-07", lu.Code);
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "resultats", "Accueil", "dernier.json")));
        Assert.True(File.Exists(Path.Combine(dossier.Racine, "resultats", "Accueil", "2026-12-21.jsonl")));
    }

    [Fact]
    public void Resultat_illisible_est_mis_de_cote_et_affiche_non_verifie()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        magasin.EnregistrerResultat(FabriqueEssai.Resultat());
        var chemin = Path.Combine(dossier.Racine, "resultats", "Accueil", "dernier.json");
        File.WriteAllText(chemin, "{ corrompu");

        var lu = magasin.LireDernierResultat("Accueil", "NET-07");
        Assert.Equal(Niveau.NonVerifie, lu.Niveau);
        Assert.NotEqual(Niveau.EnOrdre, lu.Niveau);
        Assert.True(File.Exists(chemin + ".illisible"));
    }

    [Fact]
    public void Ecriture_resultat_impossible_rend_non_verifie_et_conserve_l_ancien()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        magasin.EnregistrerResultat(FabriqueEssai.Resultat(niveau: Niveau.ASurveiller));
        var chemin = Path.Combine(dossier.Racine, "resultats", "Accueil", "dernier.json");
        var avant = File.ReadAllText(chemin);
        File.SetAttributes(chemin, FileAttributes.ReadOnly);
        try
        {
            var rendu = magasin.EnregistrerResultat(FabriqueEssai.Resultat(niveau: Niveau.EnOrdre));
            Assert.Equal(Niveau.NonVerifie, rendu.Niveau);
            Assert.NotEqual(Niveau.EnOrdre, rendu.Niveau);
            Assert.Equal(avant, File.ReadAllText(chemin));
        }
        finally
        {
            File.SetAttributes(chemin, FileAttributes.Normal);
        }

        Assert.Equal(Niveau.ASurveiller, magasin.LireDernierResultat("Accueil", "NET-07").Niveau);
    }

    [Fact]
    public void Secret_dpapi_se_relit_et_le_disque_ne_contient_pas_le_clair()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var clair = Encoding.UTF8.GetBytes("mot-de-passe-messagerie");

        Assert.True(magasin.Secrets.Enregistrer("motDePasseMessagerie", "messagerie", clair));
        var relu = magasin.Secrets.Lire("motDePasseMessagerie", "messagerie");
        Assert.Equal(clair, relu);

        var blob = File.ReadAllBytes(Path.Combine(dossier.Racine, "secrets", "motDePasseMessagerie.bin"));
        Assert.DoesNotContain("mot-de-passe-messagerie", Encoding.UTF8.GetString(blob), StringComparison.Ordinal);
        Assert.False(blob.AsSpan().IndexOf(clair) >= 0);
        Assert.Null(magasin.Secrets.Lire("motDePasseMessagerie", "autre-usage"));
        Assert.DoesNotContain("mot-de-passe-messagerie", File.ReadAllText(Path.Combine(dossier.Racine, "etat.json")), StringComparison.Ordinal);
        Assert.DoesNotContain("mot-de-passe-messagerie", FabriqueEssai.LireJournaux(dossier.Racine), StringComparison.Ordinal);
    }

    [Fact]
    public void Copie_de_config_xml_masque_le_mot_de_passe_avec_hmac()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        const string xml = """
            <config>
              <proxy>
                <password>secret-proxy-xyz</password>
              </proxy>
            </config>
            """;

        Assert.True(magasin.EnregistrerCopie("config.xml", Encoding.UTF8.GetBytes(xml)));
        var versions = magasin.VersionsCopie("config.xml");
        Assert.Single(versions);
        var copie = File.ReadAllText(versions[0]);
        Assert.DoesNotContain("secret-proxy-xyz", copie, StringComparison.Ordinal);
        Assert.Contains("••••", copie, StringComparison.Ordinal);
        Assert.True(magasin.Etat.Secrets.CleHmacCopies.Present);
        Assert.Equal("cleHmacCopies", magasin.Etat.Secrets.CleHmacCopies.Reference);
    }

    [Fact]
    public void Uninstall_ini_n_est_jamais_copie()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        Assert.False(magasin.EnregistrerCopie("uninstall.ini", "Q0=secret"u8));
        Assert.Empty(magasin.VersionsCopie("uninstall.ini"));
        Assert.False(Directory.Exists(Path.Combine(dossier.Racine, "copies", "uninstall.ini")));
    }

    [Fact]
    public void Vingt_et_unieme_copie_efface_la_plus_ancienne()
    {
        using var dossier = new DossierEssai();
        var horloge = new HorlogeFixe(new DateTimeOffset(2026, 12, 21, 8, 0, 0, TimeSpan.Zero));
        var magasin = dossier.Ouvrir(horloge: horloge);
        for (var i = 0; i < 21; i++)
        {
            Assert.True(magasin.EnregistrerCopie("MedicalProject.ini", Encoding.UTF8.GetBytes("VERSION=" + i)));
            horloge.Avancer(TimeSpan.FromSeconds(1));
        }

        Assert.Equal(20, magasin.VersionsCopie("MedicalProject.ini").Count);
    }

    [Fact]
    public void Copie_vide_est_mise_de_cote_et_la_plus_recente_lisible_reste()
    {
        using var dossier = new DossierEssai();
        var horloge = new HorlogeFixe(new DateTimeOffset(2026, 12, 21, 8, 0, 0, TimeSpan.Zero));
        var magasin = dossier.Ouvrir(horloge: horloge);
        Assert.True(magasin.EnregistrerCopie("my.ini", "port=3306"u8));
        horloge.Avancer(TimeSpan.FromSeconds(1));
        Assert.True(magasin.EnregistrerCopie("my.ini", "port=3307"u8));
        var versions = magasin.VersionsCopie("my.ini");
        Assert.Equal(2, versions.Count);
        File.WriteAllBytes(versions[1], []);

        var relu = dossier.Ouvrir(horloge: horloge);
        Assert.True(File.Exists(versions[1] + ".illisible"));
        var derniere = relu.DerniereCopieLisible("my.ini");
        Assert.NotNull(derniere);
        Assert.Equal(versions[0], derniere);
    }
}
