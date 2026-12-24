using Vigie.Service.Installation;

namespace Vigie.Service.Tests.Installation;

public sealed class FermetureProgrammesVigieTests
{
    [Fact]
    public void Pid_courant_est_exclu()
    {
        Assert.False(FermetureProgrammesVigie.DoitFermer(42, 42));
        Assert.True(FermetureProgrammesVigie.DoitFermer(7, 42));
        Assert.Equal(new[] { 7, 9 }, FermetureProgrammesVigie.PidsAFermer([7, 42, 9], 42));
    }
}
