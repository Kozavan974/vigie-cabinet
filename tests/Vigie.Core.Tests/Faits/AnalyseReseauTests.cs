using Vigie.Core.Faits;

namespace Vigie.Core.Tests.Faits;

public sealed class AnalyseReseauTests
{
    [Theory]
    [InlineData(0, 4)]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public void NetworkCategory_vers_masque_pare_feu(int categorie, int masque)
    {
        Assert.Equal(masque, AnalyseReseau.MasquePareFeuDepuisCategorie(categorie));
    }

    [Fact]
    public void Nom_local_reconnait_localhost_et_machine()
    {
        Assert.True(AnalyseReseau.EstNomLocal("localhost", "POSTE"));
        Assert.True(AnalyseReseau.EstNomLocal("127.0.0.1", "POSTE"));
        Assert.True(AnalyseReseau.EstNomLocal("::1", "POSTE"));
        Assert.True(AnalyseReseau.EstNomLocal(".", "POSTE"));
        Assert.True(AnalyseReseau.EstNomLocal("POSTE", "POSTE"));
        Assert.False(AnalyseReseau.EstNomLocal("192.168.1.10", "POSTE"));
    }
}
