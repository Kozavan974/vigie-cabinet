namespace Vigie.Tray;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var icone = new IconeBarre();
        icone.Executer();
    }
}
