using System.Net;
using Vigie.Core.Faits;
using Windows.Win32;
using Windows.Win32.Storage.FileSystem;

namespace Vigie.Service.Faits;

/// <summary>
/// Dossier des posologies : CheminMED, sinon C:\BCB\BDMED. Ne liste jamais le contenu.
/// </summary>
public sealed class ResolveurDossierBdmedWindows : IResolveurDossierBdmed
{
    public const string DossierDefaut = @"C:\BCB\BDMED";

    public ResolutionBdmed Resoudre(string? cheminMed)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(cheminMed))
            {
                return Local(DossierDefaut, uncLocalAbsent: false);
            }

            var texte = cheminMed.Trim().Trim('"').Replace('/', '\\');
            if (CheminsFaits.EstUnc(texte))
            {
                return ResoudreUnc(texte);
            }

            return Local(texte, uncLocalAbsent: false);
        }
        catch (Exception)
        {
            return new ResolutionBdmed
            {
                Dossier = DossierDefaut,
                Present = Directory.Exists(DossierDefaut),
            };
        }
    }

    private static ResolutionBdmed ResoudreUnc(string unc)
    {
        if (!EssayerDecouperUnc(unc, out var hote, out var partage, out var reste))
        {
            return Local(DossierDefaut, uncLocalAbsent: false);
        }

        if (!HoteEstCePoste(hote))
        {
            var present = Directory.Exists(unc);
            return new ResolutionBdmed { Dossier = unc, Present = present };
        }

        var local = CheminLocalDuPartage(partage);
        if (string.IsNullOrWhiteSpace(local))
        {
            return new ResolutionBdmed
            {
                Dossier = unc,
                Present = false,
                UncLocalAbsent = true,
            };
        }

        var dossier = string.IsNullOrWhiteSpace(reste) ? local : Path.Combine(local, reste);
        if (!Directory.Exists(dossier))
        {
            return new ResolutionBdmed
            {
                Dossier = dossier,
                Present = false,
                UncLocalAbsent = true,
            };
        }

        return new ResolutionBdmed { Dossier = dossier, Present = true };
    }

    private static ResolutionBdmed Local(string dossier, bool uncLocalAbsent)
    {
        var present = false;
        try
        {
            present = Directory.Exists(dossier);
        }
        catch (Exception)
        {
        }

        return new ResolutionBdmed
        {
            Dossier = dossier,
            Present = present,
            UncLocalAbsent = uncLocalAbsent,
        };
    }

    private static bool EssayerDecouperUnc(string unc, out string hote, out string partage, out string reste)
    {
        hote = "";
        partage = "";
        reste = "";
        var texte = unc.TrimStart('\\');
        var sep = texte.IndexOf('\\');
        if (sep <= 0)
        {
            return false;
        }

        hote = texte[..sep];
        var suite = texte[(sep + 1)..];
        var sep2 = suite.IndexOf('\\');
        if (sep2 < 0)
        {
            partage = suite;
            return partage.Length > 0;
        }

        partage = suite[..sep2];
        reste = suite[(sep2 + 1)..];
        return partage.Length > 0;
    }

    private static bool HoteEstCePoste(string hote)
    {
        if (hote.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || hote.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
            || hote == "."
            || hote.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!IPAddress.TryParse(hote, out var ip))
        {
            return false;
        }

        if (IPAddress.IsLoopback(ip))
        {
            return true;
        }

        try
        {
            foreach (var locale in Dns.GetHostAddresses(Dns.GetHostName()))
            {
                if (locale.Equals(ip))
                {
                    return true;
                }
            }
        }
        catch (Exception)
        {
        }

        return false;
    }

    private static string? CheminLocalDuPartage(string nomPartage)
    {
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
                    if (tampon is null || (statut != 0 && statut != 234))
                    {
                        return null;
                    }

                    var entrees = (SHARE_INFO_2*)tampon;
                    for (var i = 0; i < lus; i++)
                    {
                        var nom = entrees[i].shi2_netname.ToString();
                        if (!string.Equals(nom, nomPartage, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        var chemin = entrees[i].shi2_path.ToString();
                        return string.IsNullOrWhiteSpace(chemin) ? null : chemin;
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
        while (statut == 234);

        return null;
    }
}
