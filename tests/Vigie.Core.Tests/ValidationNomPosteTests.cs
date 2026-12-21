using Vigie.Core;

namespace Vigie.Core.Tests;

public sealed class ValidationNomPosteTests
{
    [Fact]
    public void Quarante_caracteres_ok()
    {
        Assert.True(ValidationNomPoste.EstValide(new string('A', 40)));
    }

    [Fact]
    public void Quarante_et_un_refuse()
    {
        Assert.False(ValidationNomPoste.EstValide(new string('A', 41)));
    }

    [Theory]
    [InlineData("Accueil")]
    [InlineData("Bureau Dr Martin")]
    [InlineData("Poste-1")]
    public void Caracteres_autorises(string nom) => Assert.True(ValidationNomPoste.EstValide(nom));

    [Theory]
    [InlineData("")]
    [InlineData("Accueil!")]
    [InlineData("nom_poste")]
    [InlineData("a@b")]
    public void Caracteres_interdits(string nom) => Assert.False(ValidationNomPoste.EstValide(nom));
}
