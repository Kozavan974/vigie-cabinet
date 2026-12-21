using System.Text;
using Vigie.Core.Protocole;

namespace Vigie.Core.Tests.Protocole;

public sealed class DecouverteUdpTests
{
    [Fact]
    public void Demande_valide_est_reconnue()
    {
        Assert.True(DecouverteUdp.EstDemandeValide(DecouverteUdp.CreerDemande()));
    }

    [Fact]
    public void Paquet_invalide_est_ignore()
    {
        Assert.False(DecouverteUdp.EstDemandeValide("{}"u8.ToArray()));
        Assert.False(DecouverteUdp.EstDemandeValide(Encoding.UTF8.GetBytes("pas-json")));
    }

    [Fact]
    public void Paquet_trop_long_est_ignore()
    {
        var trop = new byte[LimitesProtocole.TailleMaxDecouverteUdp + 1];
        Array.Fill(trop, (byte)'x');
        Assert.False(DecouverteUdp.EstDemandeValide(trop));
    }

    [Fact]
    public void Reponse_minimale_est_lue()
    {
        var octets = DecouverteUdp.CreerReponse("SERVEUR-CAB", "0.1.0");
        Assert.True(DecouverteUdp.EssayerLireReponse(octets, out var nom, out var version));
        Assert.Equal("SERVEUR-CAB", nom);
        Assert.Equal("0.1.0", version);
    }
}
