using Vigie.Core.Role;
using Windows.Win32;
using Windows.Win32.Storage.FileSystem;

namespace Vigie.Service.Installation;

/// <summary>
/// Partage SMB du dossier AlmaPro via NetShareEnum (jamais net share).
/// Seuls le chemin et le type de partage sont lus ; le mot de passe de partage n’est jamais utilisé.
/// </summary>
public sealed class SondePartageAlmaproWindows : ISondePartageAlmapro
{
    private const uint NerrSuccess = 0;
    private const uint ErrorMoreData = 234;

    public bool DossierAlmaproPartage()
    {
        var dossier = Normaliser(DossierAlmapro.Trouver());
        foreach (var chemin in EnumererCheminsPartages())
        {
            if (CheminsEgaux(Normaliser(chemin), dossier))
            {
                return true;
            }
        }

        return false;
    }

    internal static IReadOnlyList<string> EnumererCheminsPartages()
    {
        var chemins = new List<string>();
        uint reprise = 0;
        uint statut;
        do
        {
            unsafe
            {
                byte* tampon = null;
                uint lus = 0;
                uint total = 0;
                statut = PInvoke.NetShareEnum(
                    default,
                    2,
                    &tampon,
                    PInvoke.MAX_PREFERRED_LENGTH,
                    &lus,
                    &total,
                    &reprise);
                try
                {
                    if (tampon is null || (statut != NerrSuccess && statut != ErrorMoreData))
                    {
                        return chemins;
                    }

                    var entrees = (SHARE_INFO_2*)tampon;
                    for (var i = 0; i < lus; i++)
                    {
                        var type = entrees[i].shi2_type & SHARE_TYPE.STYPE_MASK;
                        if (type != SHARE_TYPE.STYPE_DISKTREE)
                        {
                            continue;
                        }

                        var chemin = entrees[i].shi2_path.ToString();
                        if (!string.IsNullOrWhiteSpace(chemin))
                        {
                            chemins.Add(chemin);
                        }
                    }
                }
                finally
                {
                    if (tampon is not null)
                    {
                        PInvoke.NetApiBufferFree(tampon);
                    }
                }
            }
        }
        while (statut == ErrorMoreData);

        return chemins;
    }

    private static string Normaliser(string chemin)
    {
        try
        {
            return Path.GetFullPath(chemin.Trim().TrimEnd('\\', '/'));
        }
        catch (Exception)
        {
            return chemin.Trim().TrimEnd('\\', '/');
        }
    }

    private static bool CheminsEgaux(string a, string b) =>
        string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
