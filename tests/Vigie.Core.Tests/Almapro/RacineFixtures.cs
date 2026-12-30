namespace Vigie.Core.Tests.Almapro;

internal static class RacineFixtures
{
    public static string Almapro() => Trouver("almapro");

    public static string Bcb() => Trouver("bcb");

    public static string Galss() => Trouver("galss");

    public static string FichierAlmapro(params string[] parties) =>
        Path.Combine([Almapro(), .. parties]);

    public static string FichierBcb(params string[] parties) =>
        Path.Combine([Bcb(), .. parties]);

    public static string FichierGalss(params string[] parties) =>
        Path.Combine([Galss(), .. parties]);

    private static string Trouver(string nom)
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier is not null)
        {
            var candidat = Path.Combine(dossier.FullName, "tests", "fixtures", nom);
            if (Directory.Exists(candidat))
            {
                return candidat;
            }

            dossier = dossier.Parent;
        }

        throw new DirectoryNotFoundException("fixtures " + nom);
    }
}
