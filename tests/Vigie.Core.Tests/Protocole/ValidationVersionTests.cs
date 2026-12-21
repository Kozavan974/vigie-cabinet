using Vigie.Core.Protocole;

namespace Vigie.Core.Tests.Protocole;

public sealed class ValidationVersionTests
{
    [Fact]
    public void N_et_N_moins_1_sont_acceptes()
    {
        Assert.Equal(IssueVersionProtocole.Acceptee, ValidationVersion.Evaluer(1, 1));
        Assert.Equal(IssueVersionProtocole.Precedente, ValidationVersion.Evaluer(1, 2));
        Assert.True(ValidationVersion.AccepteEchangesNormaux(1, 2));
    }

    [Fact]
    public void N_moins_2_est_trop_ancienne()
    {
        Assert.Equal(IssueVersionProtocole.TropAncienne, ValidationVersion.Evaluer(1, 3));
        Assert.False(ValidationVersion.AccepteEchangesNormaux(1, 3));
    }
}
