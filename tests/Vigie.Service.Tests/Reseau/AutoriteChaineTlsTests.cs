using System.Security.Cryptography.X509Certificates;
using Vigie.Core.Securite;
using Vigie.Service.Reseau;

namespace Vigie.Service.Tests.Reseau;

[Collection("ReseauEssai")]
public sealed class AutoriteChaineTlsTests
{
    [Fact]
    public void ExtraireAutorite_chaine_feuille_seule_sans_connue_retourne_null()
    {
        using var env = new EnvironnementReseauEssai();
        using var feuille = env.Autorite.ChargerServeur();
        using var publique = X509CertificateLoader.LoadCertificate(feuille.Export(X509ContentType.Cert));
        var chaine = new List<X509Certificate2> { new(publique) };
        try
        {
            var extraite = ClientTcpCabinet.ExtraireAutorite(publique, chaine, connue: null);
            Assert.Null(extraite);
            var detail = ClientTcpCabinet.DetailAutoriteRefusee(publique, chaine);
            Assert.Contains("chaine=1", detail, StringComparison.Ordinal);
            Assert.Contains("feuille=oui", detail, StringComparison.Ordinal);
            Assert.Contains("emetteurEgalSujet=non", detail, StringComparison.Ordinal);
        }
        finally
        {
            foreach (var cert in chaine)
            {
                cert.Dispose();
            }
        }
    }

    [Fact]
    public void ExtraireAutorite_utilise_connue_si_la_feuille_est_seule()
    {
        using var env = new EnvironnementReseauEssai();
        using var feuille = env.Autorite.ChargerServeur();
        using var publique = X509CertificateLoader.LoadCertificate(feuille.Export(X509ContentType.Cert));
        using var autorite = env.Autorite.ChargerAutorite();
        var chaine = new List<X509Certificate2> { new(publique) };
        try
        {
            using var extraite = ClientTcpCabinet.ExtraireAutorite(publique, chaine, autorite);
            Assert.NotNull(extraite);
            Assert.Equal(autorite.RawData, extraite!.RawData);
        }
        finally
        {
            foreach (var cert in chaine)
            {
                cert.Dispose();
            }
        }
    }

    [Fact]
    public async Task Appairage_client_vierge_reussit_sans_autorite_connue()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        using var clientCles = new MagasinClesEssai();
        using var client = new ClientTcpCabinet(clientCles);
        var ok = await client.AppairerAsync(
            "127.0.0.1",
            serveur.PortLocal,
            env.CodeCabinet,
            "Accueil",
            "posteCabinet");
        Assert.True(ok, (client.MotifRefus ?? "") + " " + (client.DernierTypeErreur ?? ""));
        Assert.Equal(
            env.Autorite.ChargerAutorite().RawData,
            client.CertificatAutorite!.RawData);
    }
}
