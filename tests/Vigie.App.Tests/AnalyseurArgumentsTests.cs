using Vigie.App;

namespace Vigie.App.Tests;

public sealed class AnalyseurArgumentsTests
{
    [Fact]
    public void Mode_normal_sans_argument()
    {
        var a = AnalyseurArguments.Lire([]);
        Assert.Equal(ModeLancement.Normal, a.Mode);
        Assert.False(a.Silencieux);
    }

    [Fact]
    public void Installer_silencieux_avec_code()
    {
        var a = AnalyseurArguments.Lire(["--installer", "/SILENT", "/ACCEPTE", "/CODE=KQ-4821"]);
        Assert.Equal(ModeLancement.Installer, a.Mode);
        Assert.True(a.Silencieux);
        Assert.True(a.Accepte);
        Assert.Equal("KQ-4821", a.CodeCabinet);
    }

    [Fact]
    public void Desinstaller_et_protection()
    {
        var a = AnalyseurArguments.Lire(["--desinstaller", "/VERYSILENT", "/PROTECTION=abc"]);
        Assert.Equal(ModeLancement.Desinstaller, a.Mode);
        Assert.True(a.Silencieux);
        Assert.Equal("abc", a.CodeProtection);
    }

    [Fact]
    public void Preparer_fichiers()
    {
        var a = AnalyseurArguments.Lire(["--preparer-fichiers"]);
        Assert.Equal(ModeLancement.PreparerFichiers, a.Mode);
    }

    [Fact]
    public void Commandes_installation_sans_mutex_fenetre()
    {
        Assert.True(AnalyseurArguments.UtiliseMutexFenetre(ModeLancement.Normal));
        Assert.False(AnalyseurArguments.UtiliseMutexFenetre(ModeLancement.Installer));
        Assert.False(AnalyseurArguments.UtiliseMutexFenetre(ModeLancement.Desinstaller));
        Assert.False(AnalyseurArguments.UtiliseMutexFenetre(ModeLancement.PreparerFichiers));
    }
}
