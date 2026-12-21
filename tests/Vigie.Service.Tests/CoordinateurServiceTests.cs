using Vigie.Core.Stockage;
using Vigie.Service;

namespace Vigie.Service.Tests;

public sealed class CoordinateurServiceTests
{
    [Fact]
    public void Delai_de_production_est_de_deux_minutes()
    {
        Assert.Equal(TimeSpan.FromMinutes(2), CoordinateurService.DelaiTravailLourdProduction);
    }

    [Fact]
    public void Travail_lourd_interdit_avant_le_delai_puis_autorise()
    {
        using var dossier = new DossierEssai();
        using var coordinateur = FabriqueService.Creer(dossier.Racine, TimeSpan.FromMilliseconds(250));
        coordinateur.Demarrer();

        Assert.False(coordinateur.TravailLourdAutorise);

        var limite = DateTime.UtcNow.AddSeconds(3);
        while (!coordinateur.TravailLourdAutorise && DateTime.UtcNow < limite)
        {
            Thread.Sleep(20);
        }

        Assert.True(coordinateur.TravailLourdAutorise);
    }

    [Fact]
    public void Premier_demarrage_note_un_succes_et_laisse_le_marqueur_ouvert()
    {
        using var dossier = new DossierEssai();
        using var coordinateur = FabriqueService.Creer(dossier.Racine);
        coordinateur.Demarrer();

        var historique = FabriqueService.Historique(dossier.Racine);
        Assert.Single(historique);
        Assert.Equal("service", historique[0].Genre);
        Assert.Equal("service.demarrage", historique[0].Action);
        Assert.Equal("fait", historique[0].Resultat);

        var relu = MagasinVigie.Ouvrir(dossier.Racine);
        Assert.NotNull(relu.Etat.Service);
        Assert.False(relu.Etat.Service.ArretPropre);
    }

    [Fact]
    public void Redemarrage_apres_arret_brutal_note_un_echec()
    {
        using var dossier = new DossierEssai();
        using (var premier = FabriqueService.Creer(dossier.Racine))
        {
            premier.Demarrer();
        }

        using var second = FabriqueService.Creer(dossier.Racine);
        second.Demarrer();

        var historique = FabriqueService.Historique(dossier.Racine);
        Assert.Equal(2, historique.Count);
        Assert.Equal("fait", historique[0].Resultat);
        Assert.Equal("echec", historique[1].Resultat);
        Assert.Equal("arretInattendu", historique[1].Raison);
    }

    [Fact]
    public void Arret_propre_puis_redemarrage_ne_note_pas_d_anomalie()
    {
        using var dossier = new DossierEssai();
        using (var premier = FabriqueService.Creer(dossier.Racine))
        {
            premier.Demarrer();
            premier.MarquerArretPropre();
        }

        using var second = FabriqueService.Creer(dossier.Racine);
        second.Demarrer();

        var historique = FabriqueService.Historique(dossier.Racine);
        Assert.Equal(2, historique.Count);
        Assert.All(historique, ligne => Assert.Equal("fait", ligne.Resultat));

        var relu = MagasinVigie.Ouvrir(dossier.Racine);
        Assert.False(relu.Etat.Service!.ArretPropre);
    }

    [Fact]
    public void Lecteur_en_erreur_ne_fait_pas_tomber_le_demarrage()
    {
        using var dossier = new DossierEssai();
        var lecteur = new LecteurFixe(TypeDemarrage.Complet) { Lever = true };
        using var coordinateur = FabriqueService.Creer(dossier.Racine, lecteur: lecteur);
        coordinateur.Demarrer();

        Assert.Equal(TypeDemarrage.Inconnu, coordinateur.TypeDemarrageAuLancement);
        Assert.NotNull(coordinateur.Magasin);
    }

    [Fact]
    public void Capacite_de_veille_en_erreur_reste_fausse()
    {
        using var dossier = new DossierEssai();
        var capacites = new CapacitesFixes(true) { Lever = true };
        using var coordinateur = FabriqueService.Creer(dossier.Racine, capacites: capacites);
        coordinateur.Demarrer();

        Assert.False(coordinateur.VeilleModerne);
    }

    [Fact]
    public void Etat_sans_objet_service_est_un_premier_demarrage()
    {
        using var dossier = new DossierEssai();
        var magasin = MagasinVigie.Ouvrir(dossier.Racine);
        Assert.Null(magasin.Etat.Service);

        using var coordinateur = FabriqueService.Creer(dossier.Racine);
        coordinateur.Demarrer();

        var historique = FabriqueService.Historique(dossier.Racine);
        Assert.Equal("fait", historique[0].Resultat);
        Assert.Equal("premierDemarrage", historique[0].Raison);
    }
}
