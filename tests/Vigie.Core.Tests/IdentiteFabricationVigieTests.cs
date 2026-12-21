using System.Reflection;
using Vigie.Core;
using Vigie.Core.Canal;

namespace Vigie.Core.Tests;

public sealed class IdentiteFabricationVigieTests
{
    [Fact]
    public void Lecture_assemblee_core_alignee_sur_les_metadonnees()
    {
        var assemblee = typeof(IdentiteFabricationVigie).Assembly;
        var identite = IdentiteFabricationVigie.Lire(assemblee);
        var metadonnees = assemblee.GetCustomAttributes<AssemblyMetadataAttribute>().ToList();

        var versionMeta = metadonnees.Single(a => a.Key == IdentiteFabricationVigie.CleVersion).Value;
        var testMeta = metadonnees.Single(a => a.Key == IdentiteFabricationVigie.CleVersionDeTest).Value;

        Assert.False(string.IsNullOrWhiteSpace(identite.Version));
        Assert.Equal(versionMeta, identite.Version);
        Assert.Equal(
            !string.Equals(testMeta, "false", StringComparison.OrdinalIgnoreCase),
            identite.EstVersionDeTest);
        Assert.Equal(identite.Version, VersionVigie.Courante);
        Assert.Equal(identite.Version, IdentiteFabricationVigie.Production.Version);
        Assert.Equal(identite.EstVersionDeTest, IdentiteFabricationVigie.Production.EstVersionDeTest);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Abstraction_expose_les_deux_etats(bool estVersionDeTest)
    {
        IIdentiteFabricationVigie identite = new IdentiteFabricationFixe("0.1.0-essai", estVersionDeTest);
        Assert.Equal("0.1.0-essai", identite.Version);
        Assert.Equal(estVersionDeTest, identite.EstVersionDeTest);
    }

    private sealed class IdentiteFabricationFixe : IIdentiteFabricationVigie
    {
        public IdentiteFabricationFixe(string version, bool estVersionDeTest)
        {
            Version = version;
            EstVersionDeTest = estVersionDeTest;
        }

        public string Version { get; }

        public bool EstVersionDeTest { get; }
    }
}
