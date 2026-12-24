using Vigie.Service.Canal;
using Vigie.Service.Installation;
using Vigie.Service.Tests.Canal;

namespace Vigie.Service.Tests.Installation;

public sealed class SondeCanalNommeTests
{
    [Fact]
    public void Canal_absent_injoignable()
    {
        var sonde = new SondeCanalNomme(
            "VigieAbsent" + Guid.NewGuid().ToString("N"),
            TimeSpan.Zero,
            TimeSpan.FromMilliseconds(200));
        Assert.False(sonde.Joignable());
    }

    [Fact]
    public void Canal_en_ecoute_joignable_meme_si_appelant_refuse()
    {
        using var canal = new CanalEssai(new IdentiteEssai { ProgrammeReconnu = false });
        var sonde = new SondeCanalNomme(
            canal.Nom,
            TimeSpan.FromSeconds(3),
            TimeSpan.FromMilliseconds(200));
        Assert.True(sonde.Joignable());
    }

    [Fact]
    public async Task Canal_apparait_pendant_le_delai()
    {
        var nom = "VigieRetard" + Guid.NewGuid().ToString("N");
        var sonde = new SondeCanalNomme(
            nom,
            TimeSpan.FromSeconds(4),
            TimeSpan.FromMilliseconds(200));
        using var serveur = new ServeurCanal(
            new OptionsCanal
            {
                NomCanal = nom,
                Identite = new IdentiteEssai { ProgrammeReconnu = false },
            },
            () => null,
            _ => { },
            TimeProvider.System);
        var demarrage = Task.Run(async () =>
        {
            await Task.Delay(400);
            serveur.Demarrer();
        });

        try
        {
            Assert.True(sonde.Joignable());
        }
        finally
        {
            await demarrage;
        }
    }
}
