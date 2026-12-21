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
}
