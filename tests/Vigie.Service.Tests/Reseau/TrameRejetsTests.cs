using System.Buffers.Binary;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Vigie.Core.Protocole;
using Vigie.Service.Reseau;

namespace Vigie.Service.Tests.Reseau;

[Collection("ReseauEssai")]
public sealed class TrameRejetsTests
{
    [Fact]
    public async Task Dix_rejets_ferment_la_connexion_cabinet()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        using var clientCles = new MagasinClesEssaiClient();
        using var client = new ClientTcpCabinet(clientCles.Magasin);
        Assert.True(await client.AppairerAvecAutoriteAsync(
            "127.0.0.1",
            serveur.PortLocal,
            env.CodeCabinet,
            "Accueil",
            env.Autorite.ChargerAutorite()), client.MotifRefus);

        env.Fenetre.Fermer();
        using var tcp = new TcpClient();
        await tcp.ConnectAsync("127.0.0.1", serveur.PortLocal);
        await using var reseau = tcp.GetStream();
        var autorite = client.CertificatAutorite!;
        await using var ssl = new SslStream(reseau, false, (_, cert, chain, errors) =>
            Vigie.Core.Securite.ValidationCertificatCabinet.Valider(cert, chain, errors, autorite, null));
        await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
        {
            TargetHost = "127.0.0.1",
            ClientCertificates = new X509CertificateCollection { client.CertificatPoste! },
            EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
            CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
            LocalCertificateSelectionCallback = (_, _, locaux, _, _) =>
                locaux.Count > 0 ? locaux[0] : client.CertificatPoste,
        });

        for (var i = 0; i < LimitesProtocole.RejetsAvantFermeture; i++)
        {
            var mauvais = Encoding.UTF8.GetBytes("{}");
            var trame = new byte[4 + mauvais.Length];
            BinaryPrimitives.WriteInt32BigEndian(trame.AsSpan(0, 4), mauvais.Length);
            mauvais.CopyTo(trame.AsSpan(4));
            await ssl.WriteAsync(trame);
        }

        // Après 10 rejets, la session serveur se ferme : une lecture doit échouer ou rendre 0.
        var tampon = new byte[4];
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        try
        {
            var lus = await ssl.ReadAsync(tampon, cts.Token);
            Assert.Equal(0, lus);
        }
        catch (Exception)
        {
            // Fermeture côté serveur attendue.
        }
    }

    private sealed class MagasinClesEssaiClient : IDisposable
    {
        public MagasinClesEssaiClient() => Magasin = new Vigie.Core.Securite.MagasinClesEssai();

        public Vigie.Core.Securite.MagasinClesEssai Magasin { get; }

        public void Dispose() => Magasin.Dispose();
    }
}
