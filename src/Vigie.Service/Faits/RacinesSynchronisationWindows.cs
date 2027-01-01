using System.Runtime.InteropServices;
using Microsoft.Win32;
using Vigie.Core.Faits;
using Windows.Win32;
using Windows.Win32.Storage.CloudFilters;

namespace Vigie.Service.Faits;

/// <summary>
/// Racines de synchronisation : CfGetSyncRootInfoByPath, puis
/// HKLM\...\SyncRootManager\...\UserSyncRoots (tous les SID). Jamais HKCU.
/// </summary>
public sealed class RacinesSynchronisationWindows : IRacinesSynchronisation
{
    public string? ServicePour(string chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin))
        {
            return null;
        }

        var parApi = LireParCloudFilter(chemin);
        if (!string.IsNullOrWhiteSpace(parApi) && EstServiceConnu(parApi))
        {
            return NormaliserService(parApi);
        }

        return LireParRegistre(chemin);
    }

    private static string? LireParCloudFilter(string chemin)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 16299))
        {
            return null;
        }

        try
        {
            var taille = (uint)Marshal.SizeOf<CF_SYNC_ROOT_STANDARD_INFO>() + 1024;
            var buffer = Marshal.AllocHGlobal((int)taille);
            try
            {
                uint rendus = 0;
                unsafe
                {
                    var hr = PInvoke.CfGetSyncRootInfoByPath(
                        chemin,
                        CF_SYNC_ROOT_INFO_CLASS.CF_SYNC_ROOT_INFO_STANDARD,
                        buffer.ToPointer(),
                        taille,
                        out rendus);
                    if (hr.Failed)
                    {
                        return null;
                    }
                }

                var info = Marshal.PtrToStructure<CF_SYNC_ROOT_STANDARD_INFO>(buffer);
                var nom = info.ProviderName.ToString();
                return string.IsNullOrWhiteSpace(nom) ? "cloud" : nom;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string? LireParRegistre(string chemin)
    {
        try
        {
            using var racine = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\SyncRootManager",
                writable: false);
            if (racine is null)
            {
                return null;
            }

            foreach (var fournisseur in racine.GetSubKeyNames())
            {
                using var cleFournisseur = racine.OpenSubKey(fournisseur, writable: false);
                using var racines = cleFournisseur?.OpenSubKey("UserSyncRoots", writable: false);
                if (racines is null)
                {
                    continue;
                }

                foreach (var sid in racines.GetValueNames())
                {
                    if (racines.GetValue(sid) is not string dossier || string.IsNullOrWhiteSpace(dossier))
                    {
                        continue;
                    }

                    if (EstSous(chemin, dossier))
                    {
                        return NormaliserService(fournisseur);
                    }
                }
            }
        }
        catch (Exception)
        {
        }

        return null;
    }

    private static bool EstSous(string chemin, string racine)
    {
        try
        {
            var a = Path.GetFullPath(chemin).TrimEnd('\\') + "\\";
            var b = Path.GetFullPath(racine).TrimEnd('\\') + "\\";
            return a.StartsWith(b, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool EstServiceConnu(string nom)
    {
        var n = nom.ToLowerInvariant();
        return n.Contains("onedrive", StringComparison.Ordinal)
            || n.Contains("dropbox", StringComparison.Ordinal)
            || n.Contains("google", StringComparison.Ordinal)
            || n.Contains("drive", StringComparison.Ordinal);
    }

    private static string NormaliserService(string nom)
    {
        var n = nom.ToLowerInvariant();
        if (n.Contains("onedrive", StringComparison.Ordinal))
        {
            return "OneDrive";
        }

        if (n.Contains("dropbox", StringComparison.Ordinal))
        {
            return "Dropbox";
        }

        if (n.Contains("google", StringComparison.Ordinal) || n.Contains("drive", StringComparison.Ordinal))
        {
            return "Google Drive";
        }

        return nom;
    }
}
