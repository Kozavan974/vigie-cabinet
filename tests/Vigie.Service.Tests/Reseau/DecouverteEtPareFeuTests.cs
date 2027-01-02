using System.Net;
using System.Net.Sockets;
using Vigie.Core.Protocole;
using Vigie.Service.Reseau;

namespace Vigie.Service.Tests.Reseau;

[Collection("ReseauEssai")]
public sealed class DecouverteEtPareFeuTests
{
    [Fact]
    public async Task Decouverte_udp_repond_au_paquet_valide()
    {
        using var ecoute = new EcouteDecouverte(port: 0, nomWindows: "SERVEUR-TEST");
        ecoute.Demarrer();

        using var client = new UdpClient();
        var demande = DecouverteUdp.CreerDemande();
        await client.SendAsync(demande, new IPEndPoint(IPAddress.Loopback, ecoute.PortLocal));
        var reception = await client.ReceiveAsync();
        Assert.True(DecouverteUdp.EssayerLireReponse(reception.Buffer, out var nom, out var version));
        Assert.Equal("SERVEUR-TEST", nom);
        Assert.False(string.IsNullOrWhiteSpace(version));
    }

    [Fact]
    public async Task Decouverte_udp_ignore_paquet_invalide()
    {
        using var ecoute = new EcouteDecouverte(port: 0);
        ecoute.Demarrer();

        using var client = new UdpClient();
        await client.SendAsync("{}"u8.ToArray(), new IPEndPoint(IPAddress.Loopback, ecoute.PortLocal));
        var tache = client.ReceiveAsync();
        var fini = await Task.WhenAny(tache, Task.Delay(300));
        Assert.NotSame(tache, fini);
    }

    [Fact]
    public void Pare_feu_memoire_nettoie_regle_appairage()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        Assert.True(env.PareFeu.RegleAppairagePresente);

        env.Fenetre.Fermer();
        Assert.False(env.PareFeu.RegleAppairagePresente);

        env.Fenetre.OuvrirAjoutPoste();
        Assert.True(env.PareFeu.RegleAppairagePresente);
        env.Fenetre.RestaurerApresDemarrage();
        // Restaurer retire d'abord, puis repose si fenêtre encore valide.
        Assert.True(env.PareFeu.RegleAppairagePresente);

        env.Fenetre.Fermer();
        env.PareFeu.AppliquerRegleAppairageTailscale(DateTimeOffset.UtcNow.AddMinutes(5));
        Assert.True(env.PareFeu.RegleAppairagePresente);
        // Simulation redémarrage après crash : retrait systématique.
        env.PareFeu.RetirerRegleAppairage();
        Assert.False(env.PareFeu.RegleAppairagePresente);
    }
}
