using System.Net;
using Vigie.Core.Almapro;
using Vigie.Core.Faits;

namespace Vigie.Core.Tests.Faits;

public sealed class SondeSntpSystemeTests
{
    [Fact]
    public void Double_pile_essaie_ipv4_puis_ipv6()
    {
        var ipv6 = IPAddress.Parse("2001:db8::1");
        var ipv4 = IPAddress.Parse("192.0.2.10");
        var resolveur = new ResolveurFixe([ipv6, ipv4]);
        var essais = new List<IPAddress>();
        var sonde = new SondeSntpSysteme(
            resolveur,
            (adresse, _, _) =>
            {
                essais.Add(adresse);
                return adresse.Equals(ipv4);
            });

        Assert.True(sonde.Interroger("heure.exemple.test", 123, TimeSpan.FromSeconds(3)));
        Assert.Equal([ipv4], essais);
        Assert.Equal(1, resolveur.Appels);
    }

    [Fact]
    public void Echec_ipv4_replie_sur_adresse_suivante()
    {
        var ipv6 = IPAddress.Parse("2001:db8::1");
        var ipv4 = IPAddress.Parse("192.0.2.10");
        var resolveur = new ResolveurFixe([ipv6, ipv4]);
        var essais = new List<(IPAddress Adresse, TimeSpan Reste)>();
        var sonde = new SondeSntpSysteme(
            resolveur,
            (adresse, _, reste) =>
            {
                essais.Add((adresse, reste));
                return adresse.Equals(ipv6);
            });

        Assert.True(sonde.Interroger("heure.exemple.test", 123, TimeSpan.FromSeconds(3)));
        Assert.Equal(2, essais.Count);
        Assert.Equal(ipv4, essais[0].Adresse);
        Assert.Equal(ipv6, essais[1].Adresse);
        Assert.True(essais[0].Reste > TimeSpan.Zero);
        Assert.True(essais[1].Reste > TimeSpan.Zero);
        Assert.True(essais[0].Reste <= TimeSpan.FromSeconds(3));
        Assert.True(essais[1].Reste <= essais[0].Reste);
    }

    [Fact]
    public void Port_hors_bornes_sans_resolution()
    {
        var resolveur = new ResolveurFixe([IPAddress.Parse("192.0.2.10")]);
        var sonde = new SondeSntpSysteme(resolveur, (_, _, _) => true);
        Assert.False(sonde.Interroger("heure.exemple.test", 0, TimeSpan.FromSeconds(3)));
        Assert.False(sonde.Interroger("heure.exemple.test", 65536, TimeSpan.FromSeconds(3)));
        Assert.Equal(0, resolveur.Appels);
    }

    private sealed class ResolveurFixe : IResolveurNom
    {
        private readonly IReadOnlyList<IPAddress> _adresses;

        public ResolveurFixe(IReadOnlyList<IPAddress> adresses) => _adresses = adresses;

        public int Appels { get; private set; }

        public IReadOnlyList<IPAddress> Resoudre(string nom, TimeSpan delai)
        {
            _ = nom;
            _ = delai;
            Appels++;
            return _adresses;
        }
    }
}
