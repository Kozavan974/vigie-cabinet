using Vigie.Core.Almapro;
using Vigie.Core.Faits;

namespace Vigie.Service.Faits;

/// <summary>
/// Version de l’ancienne copie de MedicalProject.ini dans le profil, sans garder
/// le nom de compte ni le chemin.
/// </summary>
public sealed class CopieProfilWindows : ISondeCopieProfil
{
    private readonly LecteurMedicalProject _lecteur;

    public CopieProfilWindows(LecteurMedicalProject? lecteur = null)
    {
        _lecteur = lecteur ?? new LecteurMedicalProject();
    }

    public string? VersionCopie()
    {
        try
        {
            var racine = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                "..",
                "Users");
            racine = Path.GetFullPath(racine);
            if (!Directory.Exists(racine))
            {
                return null;
            }

            foreach (var dossier in Directory.EnumerateDirectories(racine))
            {
                var nom = Path.GetFileName(dossier);
                if (EstCompteIgnore(nom))
                {
                    continue;
                }

                var copie = Path.Combine(
                    dossier,
                    "AppData",
                    "Local",
                    "VirtualStore",
                    "Windows",
                    "MedicalProject.ini");
                if (!File.Exists(copie))
                {
                    continue;
                }

                var lecture = _lecteur.LireFichier(copie);
                if (!string.IsNullOrWhiteSpace(lecture.Version))
                {
                    return lecture.Version;
                }
            }
        }
        catch (Exception)
        {
        }

        return null;
    }

    private static bool EstCompteIgnore(string? nom) =>
        string.IsNullOrWhiteSpace(nom)
        || nom.Equals("Public", StringComparison.OrdinalIgnoreCase)
        || nom.Equals("Default", StringComparison.OrdinalIgnoreCase)
        || nom.Equals("Default User", StringComparison.OrdinalIgnoreCase)
        || nom.Equals("All Users", StringComparison.OrdinalIgnoreCase);
}
