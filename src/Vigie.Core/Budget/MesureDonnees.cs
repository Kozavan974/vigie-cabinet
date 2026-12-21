using Vigie.Core.Stockage;

namespace Vigie.Core.Budget;

/// <summary>
/// Taille de ProgramData\Vigie, même règle que BudgetDonnees (registre à part).
/// Lecture seule, sans ouvrir le magasin ni créer de dossier.
/// </summary>
public static class MesureDonnees
{
    public static long Mesurer(string racine)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(racine);
        if (!Directory.Exists(racine))
        {
            return 0;
        }

        long total = 0;
        foreach (var fichier in Directory.EnumerateFiles(racine, "*", SearchOption.AllDirectories))
        {
            if (CheminsStockage.EstRegistre(fichier))
            {
                continue;
            }

            try
            {
                total += new FileInfo(fichier).Length;
            }
            catch (Exception)
            {
            }
        }

        return total;
    }
}
