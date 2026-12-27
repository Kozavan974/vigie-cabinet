namespace Vigie.Core.Stockage;

/// <summary>
/// Parcours des dossiers de données : ignore les accès refusés et les liens,
/// sans masquer les vraies erreurs d'entrée-sortie.
/// </summary>
public static class EnumerationDossierVigie
{
    public static EnumerationOptions Options { get; } = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
    };

    public static bool ContientFichierPfx(string racine)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(racine);
        if (!Directory.Exists(racine))
        {
            return false;
        }

        return Directory.EnumerateFiles(racine, "*.pfx", Options).Any();
    }
}
