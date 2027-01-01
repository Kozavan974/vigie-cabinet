using System.Globalization;
using System.Net;
using System.Net.Sockets;
using Vigie.Core.Almapro;

namespace Vigie.Core.Faits;

/// <summary>
/// Analyses pures des faits AlmaPro : service, pare-feu, droits, Defender, WinDev.
/// </summary>
public static class AnalyseAlmaPro
{
    public const int PortMysqlDefaut = 3306;
    public const int ProtocoleTcp = 6;
    public const int ProtocoleAny = 256;
    public const int DirectionEntree = 1;
    public const int ActionAutoriser = 1;
    public const int EtatStopped = 1;
    public const int EtatStartPending = 2;
    public const int EtatStopPending = 3;
    public const int EtatRunning = 4;
    public const int EtatContinuePending = 5;
    public const int EtatPausePending = 6;
    public const int EtatPaused = 7;
    public const int DemarrageAuto = 2;
    public const int DemarrageManuel = 3;
    public const int DemarrageDesactive = 4;
    public const uint MasqueModifierNtfs = 197055;
    public const uint MasqueChangePartage = 0x001301BF;
    public const string SidToutLeMonde = "S-1-1-0";
    public const string SidUtilisateurs = "S-1-5-32-545";

    public static string? ExtraireDefaultsFile(string? ligneCommande)
    {
        if (string.IsNullOrWhiteSpace(ligneCommande))
        {
            return null;
        }

        const string cle = "--defaults-file";
        var index = ligneCommande.IndexOf(cle, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return null;
        }

        var reste = ligneCommande[(index + cle.Length)..].TrimStart();
        if (reste.StartsWith('='))
        {
            reste = reste[1..].TrimStart();
        }

        if (reste.Length == 0)
        {
            return null;
        }

        if (reste[0] == '"')
        {
            var fin = reste.IndexOf('"', 1);
            return fin > 1 ? reste[1..fin] : null;
        }

        var espace = reste.IndexOfAny([' ', '\t']);
        return espace < 0 ? reste : reste[..espace];
    }

    public static bool EstProgrammeMysql(string? ligneCommande)
    {
        var exe = ExtraireExecutable(ligneCommande);
        if (exe is null)
        {
            return false;
        }

        var nom = Path.GetFileName(exe);
        return nom.StartsWith("mysqld", StringComparison.OrdinalIgnoreCase)
            && nom.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
    }

    public static string? ExtraireExecutable(string? ligneCommande)
    {
        if (string.IsNullOrWhiteSpace(ligneCommande))
        {
            return null;
        }

        var texte = ligneCommande.Trim();
        if (texte.StartsWith('"'))
        {
            var fin = texte.IndexOf('"', 1);
            return fin > 1 ? texte[1..fin] : null;
        }

        var espace = texte.IndexOfAny([' ', '\t']);
        return espace < 0 ? texte : texte[..espace];
    }

    public static bool PortsCouvrent(string? localPorts, int port)
    {
        if (string.IsNullOrWhiteSpace(localPorts) || localPorts.Trim() == "*")
        {
            return true;
        }

        foreach (var brut in localPorts.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (brut == "*")
            {
                return true;
            }

            var tiret = brut.IndexOf('-');
            if (tiret > 0
                && int.TryParse(brut[..tiret], NumberStyles.None, CultureInfo.InvariantCulture, out var debut)
                && int.TryParse(brut[(tiret + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var fin)
                && port >= debut
                && port <= fin)
            {
                return true;
            }

            if (int.TryParse(brut, NumberStyles.None, CultureInfo.InvariantCulture, out var unique) && unique == port)
            {
                return true;
            }
        }

        return false;
    }

    public static bool AdressesCouvrentSousReseau(
        string? remoteAddresses,
        string? adresseLocale,
        int prefixe)
    {
        if (string.IsNullOrWhiteSpace(remoteAddresses) || remoteAddresses.Trim() == "*")
        {
            return true;
        }

        foreach (var brut in DecouperAdresses(remoteAddresses))
        {
            if (JetonCouvre(brut, adresseLocale, prefixe))
            {
                return true;
            }
        }

        return false;
    }

    public static bool RegleAutoriseMysql(
        ReglePareFeuFaits regle,
        int port,
        int profilActif,
        string? adresseLocale,
        int prefixe)
    {
        if (!regle.Active
            || regle.Direction != DirectionEntree
            || regle.Action != ActionAutoriser)
        {
            return false;
        }

        if (profilActif != 0 && (regle.Profils & profilActif) == 0 && (regle.Profils & 0x7FFFFFFF) != 0x7FFFFFFF)
        {
            return false;
        }

        var protocoleOk = regle.Protocole is ProtocoleTcp or ProtocoleAny;
        if (!protocoleOk)
        {
            return false;
        }

        if (!AdressesCouvrentSousReseau(regle.AdressesDistantes, adresseLocale, prefixe))
        {
            return false;
        }

        if (ProgrammeMysqlAutorise(regle.Programme))
        {
            return PortsCouvrent(regle.PortsLocaux, port) || string.IsNullOrWhiteSpace(regle.PortsLocaux);
        }

        if (!string.IsNullOrWhiteSpace(regle.Programme))
        {
            return false;
        }

        return PortsCouvrent(regle.PortsLocaux, port);
    }

    public static bool CheminsEgaux(string? a, string? b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
        {
            return false;
        }

        try
        {
            var gauche = Path.TrimEndingDirectorySeparator(Path.GetFullPath(a.Trim().Trim('"')));
            var droite = Path.TrimEndingDirectorySeparator(Path.GetFullPath(b.Trim().Trim('"')));
            return string.Equals(gauche, droite, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }

    public static bool ProgrammeMysqlAutorise(string? applicationName)
    {
        if (string.IsNullOrWhiteSpace(applicationName))
        {
            return false;
        }

        string etendu;
        try
        {
            etendu = Environment.ExpandEnvironmentVariables(applicationName.Trim().Trim('"'));
        }
        catch (Exception)
        {
            etendu = applicationName.Trim().Trim('"');
        }

        var nom = Path.GetFileName(etendu);
        if (nom.Equals("mysqld.exe", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return nom.StartsWith("mysqld", StringComparison.OrdinalIgnoreCase)
            && nom.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
    }

    public static bool EstPareFeuWindows(string? nomProduit)
    {
        if (string.IsNullOrWhiteSpace(nomProduit))
        {
            return false;
        }

        return nomProduit.Contains("Windows Firewall", StringComparison.OrdinalIgnoreCase)
            || nomProduit.Contains("Windows Defender Firewall", StringComparison.OrdinalIgnoreCase)
            || nomProduit.Contains("Pare-feu Windows", StringComparison.OrdinalIgnoreCase)
            || nomProduit.Contains("Pare-feu Microsoft Defender", StringComparison.OrdinalIgnoreCase);
    }

    public static string? CheminDepuisRessourceDefender(string? ressource)
    {
        if (string.IsNullOrWhiteSpace(ressource))
        {
            return null;
        }

        var texte = ressource.Trim().Trim('"');
        var prefixes = new[] { "containerfile:_", "file:_", "containerfile:", "file:" };
        foreach (var prefixe in prefixes)
        {
            if (texte.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase))
            {
                texte = texte[prefixe.Length..];
                break;
            }
        }

        texte = texte.Trim().Trim('"').Replace('/', '\\');
        return texte.Length == 0 ? null : texte;
    }

    public static bool RessourceSousDossier(string? ressource, string dossier)
    {
        var chemin = CheminDepuisRessourceDefender(ressource);
        if (chemin is null || string.IsNullOrWhiteSpace(dossier))
        {
            return false;
        }

        try
        {
            var normalise = Path.GetFullPath(chemin);
            var racine = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dossier));
            return GardeCheminsAlmaPro.EstSousOuEgal(normalise, racine);
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool DroitsSuffisants(DroitsDossierFaits? droits)
    {
        if (droits is null || !droits.DescripteurLu)
        {
            return false;
        }

        if (droits.DaclNulle)
        {
            return true;
        }

        if (droits.RefuseToutLeMonde || droits.RefuseUtilisateurs)
        {
            return false;
        }

        return droits.AutoriseToutLeMonde || droits.AutoriseUtilisateurs;
    }

    public static void EvaluerDacl(
        IReadOnlyList<AceFaits> aces,
        uint masqueRequis,
        out bool autoriseToutLeMonde,
        out bool autoriseUtilisateurs,
        out bool refuseToutLeMonde,
        out bool refuseUtilisateurs)
    {
        autoriseToutLeMonde = false;
        autoriseUtilisateurs = false;
        refuseToutLeMonde = false;
        refuseUtilisateurs = false;
        foreach (var ace in aces)
        {
            if (ace.InheritOnly)
            {
                continue;
            }

            var concerneTout = ace.Sid == SidToutLeMonde;
            var concerneUsers = ace.Sid == SidUtilisateurs || concerneTout;
            if (!concerneUsers)
            {
                continue;
            }

            if (ace.Refuse && (ace.Masque & masqueRequis) != 0)
            {
                if (concerneTout)
                {
                    refuseToutLeMonde = true;
                    refuseUtilisateurs = true;
                }
                else
                {
                    refuseUtilisateurs = true;
                }
            }
            else if (!ace.Refuse && (ace.Masque & masqueRequis) == masqueRequis)
            {
                if (concerneTout)
                {
                    autoriseToutLeMonde = true;
                }

                if (ace.Sid == SidUtilisateurs)
                {
                    autoriseUtilisateurs = true;
                }
            }
        }
    }

    public static bool EstFamilleWinDev(string nomFichier, int famille)
    {
        if (!nomFichier.StartsWith("wd", StringComparison.OrdinalIgnoreCase)
            || !nomFichier.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
            || nomFichier.Length < 8)
        {
            return false;
        }

        if (!int.TryParse(nomFichier.AsSpan(2, 3), NumberStyles.None, CultureInfo.InvariantCulture, out var nnn))
        {
            return false;
        }

        return nnn == famille && nnn != 250;
    }

    public static bool EstWdVm(string nomFichier, out int famille)
    {
        famille = 0;
        if (nomFichier.Length < 9
            || !nomFichier.StartsWith("wd", StringComparison.OrdinalIgnoreCase)
            || !nomFichier.EndsWith("vm.dll", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return int.TryParse(nomFichier.AsSpan(2, 3), NumberStyles.None, CultureInfo.InvariantCulture, out famille)
            && famille != 250;
    }

    public static string NomFichierSur(string? chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin))
        {
            return "";
        }

        var nom = Path.GetFileName(chemin.Trim().Trim('"'));
        if (nom.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return "";
        }

        return nom;
    }

    private static IEnumerable<string> DecouperAdresses(string remoteAddresses)
    {
        foreach (var brut in remoteAddresses.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            yield return brut;
        }
    }

    private static bool JetonCouvre(string jeton, string? adresseLocale, int prefixe)
    {
        if (jeton == "*")
        {
            return true;
        }

        if (jeton.Equals("LocalSubnet", StringComparison.OrdinalIgnoreCase)
            || jeton.Equals("LocalSubnet4", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(adresseLocale)
            || !IPAddress.TryParse(adresseLocale, out var local)
            || local.AddressFamily != AddressFamily.InterNetwork)
        {
            return false;
        }

        var tiret = jeton.IndexOf('-');
        if (tiret > 0
            && IPAddress.TryParse(jeton[..tiret], out var debut)
            && IPAddress.TryParse(jeton[(tiret + 1)..], out var fin)
            && debut.AddressFamily == AddressFamily.InterNetwork
            && fin.AddressFamily == AddressFamily.InterNetwork)
        {
            return CouvreSousReseauParPlage(local, prefixe, debut, fin);
        }

        var slash = jeton.IndexOf('/');
        if (slash > 0)
        {
            var gauche = jeton[..slash];
            var droite = jeton[(slash + 1)..];
            if (!IPAddress.TryParse(gauche, out var reseau) || reseau.AddressFamily != AddressFamily.InterNetwork)
            {
                return false;
            }

            int bits;
            if (droite.Contains('.', StringComparison.Ordinal))
            {
                if (!IPAddress.TryParse(droite, out var masque))
                {
                    return false;
                }

                bits = PrefixDepuisMasque(masque);
            }
            else if (!int.TryParse(droite, NumberStyles.None, CultureInfo.InvariantCulture, out bits))
            {
                return false;
            }

            return SousReseauInclus(local, prefixe, reseau, bits);
        }

        if (IPAddress.TryParse(jeton, out var unique) && unique.AddressFamily == AddressFamily.InterNetwork)
        {
            return SousReseauInclus(local, prefixe, unique, 32);
        }

        return false;
    }

    private static bool CouvreSousReseauParPlage(IPAddress local, int prefixe, IPAddress debut, IPAddress fin)
    {
        var (reseau, broadcast) = BornesSousReseau(local, prefixe);
        return VersUInt(debut) <= reseau && VersUInt(fin) >= broadcast;
    }

    private static bool SousReseauInclus(IPAddress local, int prefixeLocal, IPAddress reseauRegle, int prefixeRegle)
    {
        if (prefixeRegle < 0 || prefixeRegle > 32 || prefixeLocal < 0 || prefixeLocal > 32)
        {
            return false;
        }

        if (prefixeRegle > prefixeLocal)
        {
            return false;
        }

        var (reseauLocal, _) = BornesSousReseau(local, prefixeLocal);
        var masque = prefixeRegle == 0 ? 0u : uint.MaxValue << (32 - prefixeRegle);
        return (reseauLocal & masque) == (VersUInt(reseauRegle) & masque);
    }

    private static (uint Reseau, uint Broadcast) BornesSousReseau(IPAddress adresse, int prefixe)
    {
        var ip = VersUInt(adresse);
        var bits = Math.Clamp(prefixe, 0, 32);
        var masque = bits == 0 ? 0u : uint.MaxValue << (32 - bits);
        var reseau = ip & masque;
        var broadcast = reseau | ~masque;
        return (reseau, broadcast);
    }

    private static int PrefixDepuisMasque(IPAddress masque)
    {
        var v = VersUInt(masque);
        var bits = 0;
        for (var i = 31; i >= 0; i--)
        {
            if ((v & (1u << i)) == 0)
            {
                break;
            }

            bits++;
        }

        return bits;
    }

    private static uint VersUInt(IPAddress adresse)
    {
        var octets = adresse.GetAddressBytes();
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(octets);
        }

        return BitConverter.ToUInt32(octets, 0);
    }
}
