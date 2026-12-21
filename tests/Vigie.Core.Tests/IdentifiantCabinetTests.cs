using Vigie.Core;

namespace Vigie.Core.Tests;

public sealed class IdentifiantCabinetTests
{
    [Fact]
    public void Accents_et_espaces()
    {
        var id = IdentifiantCabinet.Calculer("Hôpital du Nord", "7f3a91bb");
        Assert.Equal("HOPIT-7F3A", id);
    }

    [Fact]
    public void Nom_court()
    {
        var id = IdentifiantCabinet.Calculer("Lilas", "7f3a91bb");
        Assert.Equal("LILAS-7F3A", id);
    }

    [Fact]
    public void Espaces_retires()
    {
        var id = IdentifiantCabinet.Calculer("A B C D E F", "abcd");
        Assert.Equal("ABCDE-ABCD", id);
    }

    [Fact]
    public void Cabinet_des_Lilas_donne_LILAS()
    {
        var id = IdentifiantCabinet.Calculer("Cabinet des Lilas", "7f3a91bb");
        Assert.Equal("LILAS-7F3A", id);
    }

    [Fact]
    public void Prefixes_generiques_ignores()
    {
        Assert.Equal("LILAS-7F3A", IdentifiantCabinet.Calculer("Maison de santé des Lilas", "7f3a91bb"));
        Assert.Equal("NORD-7F3A", IdentifiantCabinet.Calculer("Centre médical du Nord", "7f3a91bb"));
        Assert.Equal("MARTI-7F3A", IdentifiantCabinet.Calculer("Dr Martin", "7f3a91bb"));
    }

    [Fact]
    public void Repli_si_seulement_des_prefixes()
    {
        var id = IdentifiantCabinet.Calculer("Cabinet", "7f3a91bb");
        Assert.Equal("CABIN-7F3A", id);
    }
}
