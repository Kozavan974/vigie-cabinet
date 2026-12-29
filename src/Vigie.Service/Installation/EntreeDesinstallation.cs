namespace Vigie.Service.Installation;

/// <summary>
/// Constate un retrait déjà fait sans ouvrir ni recréer le stockage.
/// </summary>
public static class EntreeDesinstallation
{
    public static bool DejaRetireSansOuvrir(string racineDonnees, IGestionnaireServiceWindows service)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(racineDonnees);
        ArgumentNullException.ThrowIfNull(service);

        if (File.Exists(Path.Combine(racineDonnees, "etat.json"))
            || Directory.Exists(racineDonnees))
        {
            return false;
        }

        try
        {
            return !service.LireEtat().Existe;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
