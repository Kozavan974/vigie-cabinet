using Vigie.Core.Stockage;
using Vigie.Service;
using Vigie.Service.Installation;
using Vigie.Service.Reseau;
using Vigie.Service.Tests;

namespace Vigie.Service.Tests.Installation;

public sealed class AppairageEtatPersistanceTests
{
    [Fact]
    public void Arret_propre_et_verification_conservent_l_appairage()
    {
        using var dossier = new DossierEssai();
        var magasin = MagasinVigie.Ouvrir(dossier.Racine);
        magasin.Etat.Role = "posteCabinet";
        magasin.Etat.NomPoste = "Laurent";
        magasin.Etat.Cabinet.NomCabinet = "Cabinet Terra";
        Assert.True(magasin.EcrireEtat(magasin.Etat));

        using var coordinateur = FabriqueService.Creer(dossier.Racine);
        coordinateur.Demarrer();
        Assert.False(coordinateur.Magasin!.Etat.Appairage.Relie);

        var autre = MagasinVigie.Ouvrir(dossier.Racine);
        Assert.True(autre.MettreAJourEtat(etat =>
        {
            etat.Appairage.Relie = true;
            etat.Appairage.AdresseServeur = "192.168.7.128";
            etat.Appairage.NomWindowsServeur = "SERVEUR-LABO";
            etat.Appairage.EmpreinteAutorite = "AABBCCDD";
            etat.Appairage.EmpreinteCertificatPoste = "11223344";
            etat.Appairage.FinCertificatPoste = DateTimeOffset.UtcNow.AddYears(5);
            etat.Cabinet.IdentifiantCabinet = "TERRA-47DB";
        }));

        coordinateur.MarquerArretPropre();
        var apresArret = MagasinVigie.Ouvrir(dossier.Racine).Etat;
        Assert.True(apresArret.Appairage.Relie);
        Assert.Equal("TERRA-47DB", apresArret.Cabinet.IdentifiantCabinet);
        Assert.Equal("SERVEUR-LABO", apresArret.Appairage.NomWindowsServeur);
        Assert.Equal("AABBCCDD", apresArret.Appairage.EmpreinteAutorite);
        Assert.Equal("11223344", apresArret.Appairage.EmpreinteCertificatPoste);
        Assert.True(apresArret.Service!.ArretPropre);

        var verif = new VerificationInstallation(
            new ServiceMemoire(),
            new AclMemoire(),
            new SignatureFixe(),
            new GestionnairePareFeuMemoire(),
            new EcouteFixe(),
            new IconeMemoire(),
            new CanalFixe(),
            TimeProvider.System,
            true,
            "prog",
            dossier.Racine);
        var resultat = verif.Executer(coordinateur.Magasin.Etat);
        verif.Consigner(coordinateur.Magasin, resultat);

        var apresVerif = MagasinVigie.Ouvrir(dossier.Racine).Etat;
        Assert.True(apresVerif.Appairage.Relie);
        Assert.Equal("TERRA-47DB", apresVerif.Cabinet.IdentifiantCabinet);
        Assert.Equal("SERVEUR-LABO", apresVerif.Appairage.NomWindowsServeur);
        Assert.Equal("AABBCCDD", apresVerif.Appairage.EmpreinteAutorite);
        Assert.NotNull(apresVerif.VerificationInstallation);
    }

    [Fact]
    public void Redemarrage_du_service_relit_relie_true()
    {
        using var dossier = new DossierEssai();
        var magasin = MagasinVigie.Ouvrir(dossier.Racine);
        magasin.Etat.Role = "posteCabinet";
        Assert.True(magasin.EcrireEtat(magasin.Etat));

        using (var premier = FabriqueService.Creer(dossier.Racine))
        {
            premier.Demarrer();
            var autre = MagasinVigie.Ouvrir(dossier.Racine);
            Assert.True(autre.MettreAJourEtat(etat =>
            {
                etat.Appairage.Relie = true;
                etat.Cabinet.IdentifiantCabinet = "TERRA-47DB";
                etat.Appairage.NomWindowsServeur = "SERVEUR-LABO";
                etat.Appairage.EmpreinteAutorite = "AABBCCDD";
                etat.Appairage.EmpreinteCertificatPoste = "11223344";
            }));
            premier.MarquerArretPropre();
        }

        using var second = FabriqueService.Creer(dossier.Racine);
        second.Demarrer();
        Assert.True(second.Magasin!.Etat.Appairage.Relie);
        Assert.Equal("TERRA-47DB", second.Magasin.Etat.Cabinet.IdentifiantCabinet);
        Assert.Equal("SERVEUR-LABO", second.Magasin.Etat.Appairage.NomWindowsServeur);
        Assert.False(second.Magasin.Etat.Service!.ArretPropre);
    }
}
