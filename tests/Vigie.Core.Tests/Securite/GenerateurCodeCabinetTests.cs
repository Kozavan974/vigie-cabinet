using Vigie.Core.Securite;

namespace Vigie.Core.Tests.Securite;

public sealed class GenerateurCodeCabinetTests
{
    [Fact]
    public void Code_genere_est_valide_sans_I_ni_O()
    {
        for (var i = 0; i < 50; i++)
        {
            var code = GenerateurCodeCabinet.Generer();
            Assert.True(GenerateurCodeCabinet.EstValide(code), code);
            Assert.DoesNotContain('I', code);
            Assert.DoesNotContain('O', code);
        }
    }

    [Theory]
    [InlineData("KQ-4821", true)]
    [InlineData("AB-0000", true)]
    [InlineData("IO-1234", false)]
    [InlineData("KQ4821", false)]
    [InlineData("kq-4821", false)]
    public void Validation(string code, bool ok) => Assert.Equal(ok, GenerateurCodeCabinet.EstValide(code));
}
