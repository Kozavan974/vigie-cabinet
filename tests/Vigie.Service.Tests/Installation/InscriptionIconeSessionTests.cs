using Vigie.Service.Installation;

namespace Vigie.Service.Tests.Installation;

public sealed class InscriptionIconeSessionTests
{
    [Theory]
    [InlineData("\"C:\\Program Files\\Vigie\\Vigie.Tray.exe\"")]
    [InlineData("C:\\Program Files\\Vigie\\Vigie.Tray.exe")]
    [InlineData("  \"C:\\Program Files\\Vigie\\Vigie.Tray.exe\"  ")]
    [InlineData("\"C:\\Program Files\\Vigie\\vigie.tray.exe\"")]
    public void Valeur_run_acceptee(string valeur)
    {
        Assert.True(InscriptionIconeSessionWindows.CheminTrayInscrit(valeur));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("C:\\Program Files\\Vigie\\Vigie.App.exe")]
    [InlineData("C:\\Windows\\notepad.exe")]
    [InlineData("\"C:\\Temp\\autre.exe\"")]
    [InlineData("\"\"")]
    public void Valeur_run_refusee(string? valeur)
    {
        Assert.False(InscriptionIconeSessionWindows.CheminTrayInscrit(valeur));
    }
}
