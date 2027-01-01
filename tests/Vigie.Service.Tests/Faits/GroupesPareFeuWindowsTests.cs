using Vigie.Service.Faits;

namespace Vigie.Service.Tests.Faits;

public sealed class GroupesPareFeuWindowsTests
{
    [Fact]
    public void Variant_true_moins_un_est_actif()
    {
        Assert.True(GroupesPareFeuWindows.EstVariantTrue(true));
        Assert.True(GroupesPareFeuWindows.EstVariantTrue((short)-1));
        Assert.True(GroupesPareFeuWindows.EstVariantTrue(-1));
        Assert.False(GroupesPareFeuWindows.EstVariantTrue(false));
        Assert.False(GroupesPareFeuWindows.EstVariantTrue((short)0));
        Assert.False(GroupesPareFeuWindows.EstVariantTrue(1));
    }
}
