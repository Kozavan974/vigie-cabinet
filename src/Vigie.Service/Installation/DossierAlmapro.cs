using Microsoft.Win32;

namespace Vigie.Service.Installation;

/// <summary>
/// Dossier d’installation d’AlmaPro : registre Uninstall, sinon C:\almapro.
/// </summary>
internal static class DossierAlmapro
{
    public static string Trouver()
    {
        foreach (var chemin in new[]
                 {
                     @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\AlmaProWD",
                     @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\AlmaProWD",
                 })
        {
            try
            {
                using var cle = Registry.LocalMachine.OpenSubKey(chemin, writable: false);
                var lieu = cle?.GetValue("InstallLocation") as string;
                if (!string.IsNullOrWhiteSpace(lieu) && Directory.Exists(lieu))
                {
                    return Path.GetFullPath(lieu.Trim().TrimEnd('\\', '/'));
                }
            }
            catch (Exception)
            {
            }
        }

        return @"C:\almapro";
    }
}
