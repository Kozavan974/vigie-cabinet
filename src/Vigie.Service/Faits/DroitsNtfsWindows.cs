using Vigie.Core.Faits;
using Windows.Win32.Security.Authorization;

namespace Vigie.Service.Faits;

/// <summary>
/// DACL NTFS d’un dossier, sans lister son contenu.
/// </summary>
public sealed class DroitsNtfsWindows : ISondeDroitsNtfs
{
    public DroitsDossierFaits Lire(string dossier)
    {
        if (string.IsNullOrWhiteSpace(dossier))
        {
            return new DroitsDossierFaits { DescripteurLu = false };
        }

        try
        {
            if (!Directory.Exists(dossier))
            {
                return new DroitsDossierFaits { DescripteurLu = false };
            }

            return LecteurDaclWindows.DepuisNom(
                dossier,
                SE_OBJECT_TYPE.SE_FILE_OBJECT,
                AnalyseAlmaPro.MasqueModifierNtfs);
        }
        catch (Exception)
        {
            return new DroitsDossierFaits { DescripteurLu = false };
        }
    }
}
