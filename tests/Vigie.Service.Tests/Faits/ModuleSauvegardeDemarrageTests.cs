using Vigie.Service.Faits;

namespace Vigie.Service.Tests.Faits;

public sealed class ModuleSauvegardeDemarrageTests
{
    [Fact]
    public void RunOnce_n_est_pas_dans_les_cles_de_demarrage_permanent()
    {
        Assert.DoesNotContain(
            "RunOnce",
            ModuleSauvegardeAutonomeWindows.CheminsRunPermanent,
            StringComparer.OrdinalIgnoreCase);
        Assert.Contains(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run",
            ModuleSauvegardeAutonomeWindows.CheminsRunPermanent,
            StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void Commande_reconnait_le_nom_exact_de_l_exe()
    {
        Assert.True(ModuleSauvegardeAutonomeWindows.CommandeLanceModule(
            @"""C:\Program Files (x86)\Sauvegarde autonome AlmaPro MySQL\Sauvegarde autonome AlmaPro MySQL.exe"" /quiet"));
        Assert.False(ModuleSauvegardeAutonomeWindows.CommandeLanceModule(
            @"C:\Windows\notepad.exe"));
    }

    [Fact]
    public void Sid_systeme_et_classes_exclus()
    {
        Assert.False(ModuleSauvegardeAutonomeWindows.SidUtilisateurCharge(".DEFAULT"));
        Assert.False(ModuleSauvegardeAutonomeWindows.SidUtilisateurCharge("S-1-5-18"));
        Assert.False(ModuleSauvegardeAutonomeWindows.SidUtilisateurCharge("S-1-5-19"));
        Assert.False(ModuleSauvegardeAutonomeWindows.SidUtilisateurCharge("S-1-5-20"));
        Assert.False(ModuleSauvegardeAutonomeWindows.SidUtilisateurCharge("S-1-5-21-1-2-3-1001_Classes"));
        Assert.True(ModuleSauvegardeAutonomeWindows.SidUtilisateurCharge("S-1-5-21-1-2-3-1001"));
    }
}
