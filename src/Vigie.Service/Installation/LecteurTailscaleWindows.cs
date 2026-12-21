using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Microsoft.Win32;
using Vigie.Service.Canal;

namespace Vigie.Service.Installation;

/// <summary>
/// Lecture seule de Tailscale : chemin du registre, signature, status --json.
/// </summary>
public sealed class LecteurTailscaleWindows
{
    public IReadOnlyList<IPAddress> ListerAdressesPairs()
    {
        var exe = TrouverExecutable();
        if (exe is null)
        {
            return [];
        }

        try
        {
            using var processus = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = "status --json",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                },
            };
            if (!processus.Start())
            {
                return [];
            }

            if (!processus.WaitForExit(4000))
            {
                return [];
            }

            var json = processus.StandardOutput.ReadToEnd();
            return ExtraireAdresses(json);
        }
        catch (Exception)
        {
            return [];
        }
    }

    internal static string? TrouverExecutable()
    {
        foreach (var candidat in CheminsCandidats())
        {
            if (CheminAutorise(candidat) && File.Exists(candidat) && SignatureAuthenticode.EstSigne(candidat))
            {
                return candidat;
            }
        }

        return null;
    }

    private static IEnumerable<string> CheminsCandidats()
    {
        foreach (var (racine, nom) in new[]
                 {
                     (Registry.LocalMachine, @"SOFTWARE\Tailscale IPN"),
                     (Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Tailscale IPN"),
                 })
        {
            string? dossier = null;
            try
            {
                using var cle = racine.OpenSubKey(nom, writable: false);
                dossier = cle?.GetValue("InstallDir") as string
                    ?? cle?.GetValue("InstallLocation") as string
                    ?? cle?.GetValue("") as string;
            }
            catch (Exception)
            {
            }

            if (!string.IsNullOrWhiteSpace(dossier))
            {
                var exe = Path.Combine(dossier.Trim().Trim('"'), "tailscale.exe");
                yield return exe;
            }
        }

        foreach (var uninstall in new[]
                 {
                     @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Tailscale",
                     @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Tailscale",
                 })
        {
            string? lieu = null;
            try
            {
                using var cle = Registry.LocalMachine.OpenSubKey(uninstall, writable: false);
                lieu = cle?.GetValue("InstallLocation") as string;
            }
            catch (Exception)
            {
            }

            if (!string.IsNullOrWhiteSpace(lieu))
            {
                yield return Path.Combine(lieu.Trim().Trim('"'), "tailscale.exe");
            }
        }

        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Tailscale",
            "tailscale.exe");
    }

    internal static bool CheminAutorise(string chemin)
    {
        try
        {
            var complet = Path.GetFullPath(chemin);
            var programmes = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var programmesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            return EstSous(complet, programmes) || EstSous(complet, programmesX86);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool EstSous(string chemin, string racine)
    {
        if (string.IsNullOrWhiteSpace(racine))
        {
            return false;
        }

        var prefixe = Path.GetFullPath(racine).TrimEnd('\\') + "\\";
        return chemin.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase);
    }

    internal static IReadOnlyList<IPAddress> ExtraireAdresses(string json)
    {
        var adresses = new List<IPAddress>();
        if (string.IsNullOrWhiteSpace(json) || json.Length > 512_000)
        {
            return adresses;
        }

        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Disallow,
                AllowTrailingCommas = false,
                MaxDepth = 8,
            });
            if (doc.RootElement.TryGetProperty("Peer", out var peers) && peers.ValueKind == JsonValueKind.Object)
            {
                foreach (var peer in peers.EnumerateObject())
                {
                    AjouterIps(peer.Value, adresses);
                }
            }
        }
        catch (JsonException)
        {
        }

        return adresses;
    }

    private static void AjouterIps(JsonElement peer, List<IPAddress> adresses)
    {
        if (!peer.TryGetProperty("TailscaleIPs", out var ips) || ips.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (var ip in ips.EnumerateArray())
        {
            if (ip.ValueKind == JsonValueKind.String
                && IPAddress.TryParse(ip.GetString(), out var adresse)
                && Vigie.Core.Almapro.AdressesReseau.EstTailscale(adresse))
            {
                adresses.Add(adresse);
            }
        }
    }
}
