using System.Net;
using Vigie.Core.Almapro;
using Vigie.Core.Faits;

namespace Vigie.Core.Tests.Faits;

public sealed class AnalyseTeleservicesTests
{
    [Theory]
    [InlineData("Mauritius Standard Time", "reunion")]
    [InlineData("Indian/Reunion", "reunion")]
    [InlineData("E. Africa Standard Time", "mayotte")]
    [InlineData("Indian/Mayotte", "mayotte")]
    [InlineData("SA Western Standard Time", "antilles")]
    [InlineData("America/Guadeloupe", "antilles")]
    [InlineData("America/Martinique", "antilles")]
    [InlineData("SA Eastern Standard Time", "guyane")]
    [InlineData("America/Cayenne", "guyane")]
    [InlineData("Hawaiian Standard Time", "pacifique")]
    [InlineData("Central Pacific Standard Time", "pacifique")]
    [InlineData("UTC+12", "pacifique")]
    [InlineData("Pacific/Noumea", "pacifique")]
    [InlineData("Pacific/Tahiti", "pacifique")]
    [InlineData("Pacific/Wallis", "pacifique")]
    [InlineData("Marquesas Standard Time", "pacifique")]
    [InlineData("UTC-09", "pacifique")]
    public void Fuseau_loin_de_la_metropole(string id, string region)
    {
        Assert.Equal(region, AnalyseTeleservices.RegionDepuisFuseau(id));
    }

    [Theory]
    [InlineData("Romance Standard Time")]
    [InlineData("Greenland Standard Time")]
    [InlineData("Saint Pierre Standard Time")]
    [InlineData("America/Miquelon")]
    [InlineData("")]
    public void Fuseau_hors_liste_sans_region(string id)
    {
        Assert.Null(AnalyseTeleservices.RegionDepuisFuseau(id));
    }

    [Fact]
    public void CurrentProfileTypes_seulement_un_bit()
    {
        Assert.Equal(1, AnalyseTeleservices.ProfilDepuisCurrentProfileTypes(1));
        Assert.Equal(2, AnalyseTeleservices.ProfilDepuisCurrentProfileTypes(2));
        Assert.Equal(4, AnalyseTeleservices.ProfilDepuisCurrentProfileTypes(4));
        Assert.Equal(0, AnalyseTeleservices.ProfilDepuisCurrentProfileTypes(3));
        Assert.Equal(0, AnalyseTeleservices.ProfilDepuisCurrentProfileTypes(6));
        Assert.Equal(0, AnalyseTeleservices.ProfilDepuisCurrentProfileTypes(7));
    }

    [Fact]
    public void Sortie_bloquee_seulement_si_parefeu_actif()
    {
        Assert.True(AnalyseTeleservices.SortieBloqueeParPareFeu(true, 0));
        Assert.False(AnalyseTeleservices.SortieBloqueeParPareFeu(false, 0));
        Assert.False(AnalyseTeleservices.SortieBloqueeParPareFeu(true, 1));
    }

    [Theory]
    [InlineData(null, true, 123)]
    [InlineData("", true, 123)]
    [InlineData("1234", true, 1234)]
    [InlineData("0", false, 0)]
    [InlineData("65536", false, 0)]
    [InlineData("abc", false, 0)]
    [InlineData("12.5", false, 0)]
    public void Port_heure(string? texte, bool ok, int port)
    {
        Assert.Equal(ok, AnalyseTeleservices.TryLirePortHeure(texte, out var lu));
        Assert.Equal(port, lu);
    }

    [Fact]
    public void Requete_sntp_48_octets()
    {
        var paquet = AnalyseTeleservices.CreerRequeteSntp();
        Assert.Equal(48, paquet.Length);
        Assert.Equal(0x23, paquet[0]);
        Assert.All(paquet.Skip(1), b => Assert.Equal(0, b));
    }

    [Fact]
    public void Reponse_sntp_valide()
    {
        Assert.True(AnalyseTeleservices.ReponseSntpValide(PaquetServeur()));
    }

    [Fact]
    public void Reponse_sntp_strate_zero_refusee()
    {
        var p = PaquetServeur();
        p[1] = 0;
        Assert.False(AnalyseTeleservices.ReponseSntpValide(p));
    }

    [Fact]
    public void Reponse_sntp_li_trois_refusee()
    {
        var p = PaquetServeur();
        p[0] = (byte)((3 << 6) | (4 << 3) | 4);
        Assert.False(AnalyseTeleservices.ReponseSntpValide(p));
    }

    [Fact]
    public void Reponse_sntp_mode_client_refusee()
    {
        var p = PaquetServeur();
        p[0] = 0x23;
        Assert.False(AnalyseTeleservices.ReponseSntpValide(p));
    }

    [Fact]
    public void Reponse_sntp_transmit_nul_refusee()
    {
        var p = PaquetServeur();
        for (var i = 40; i < 48; i++)
        {
            p[i] = 0;
        }

        Assert.False(AnalyseTeleservices.ReponseSntpValide(p));
    }

    [Fact]
    public void Adresses_sntp_ipv4_avant_ipv6()
    {
        var ipv6 = IPAddress.Parse("2001:db8::1");
        var ipv4 = IPAddress.Parse("192.0.2.10");
        var ipv6b = IPAddress.Parse("2001:db8::2");
        var ipv4b = IPAddress.Parse("192.0.2.11");
        var ordre = AnalyseTeleservices.OrdonnerAdressesSntp([ipv6, ipv4, ipv6b, ipv4b]);
        Assert.Equal([ipv4, ipv4b, ipv6, ipv6b], ordre);
    }

    [Fact]
    public void Version_trois_et_quatre_segments()
    {
        Assert.True(VersionAlmaPro.Comparer("4.4.0", "4.4.0.9") < 0);
        Assert.True(VersionAlmaPro.Comparer("4.4.0.9", "4.4.0.10") < 0);
        Assert.True(VersionAlmaPro.Comparer("4.4.0", "4.4.0.10") < 0);
    }

    private static byte[] PaquetServeur()
    {
        var p = new byte[48];
        p[0] = (byte)((0 << 6) | (4 << 3) | 4);
        p[1] = 2;
        p[40] = 1;
        return p;
    }
}
