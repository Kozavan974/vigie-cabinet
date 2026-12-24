using Vigie.Core;

namespace Vigie.Tray;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var issue = GardeInstance.Essayer(GardeInstance.NomTray, out var garde);
        if (issue != IssueGardeInstance.Acquise || garde is null)
        {
            return;
        }

        using (garde)
        using (var icone = new IconeBarre())
        {
            icone.Executer();
        }
    }
}
