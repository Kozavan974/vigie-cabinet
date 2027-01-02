using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace Vigie.Core.Faits;

/// <summary>
/// Règles pures du groupe Téléservices : fuseaux, port d’heure, réponse SNTP.
/// </summary>
public static class AnalyseTeleservices
{
    public const string AdressePingInternet = "8.8.8.8";
    public const int EssaisPing = 3;
    public const int PortHeureDefaut = 123;
    public const int ActionPareFeuBloquer = 0;
    public const byte PremierOctetRequeteSntp = 0x23;

    public static readonly TimeSpan DelaiPing = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan DelaiSntp = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan DelaiConseil = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan DelaiDns = TimeSpan.FromSeconds(2);

    public static readonly IPAddress AdressePing = IPAddress.Parse(AdressePingInternet);

    /// <summary>
    /// IPv4 d’abord, puis IPv6, en conservant l’ordre relatif de chaque famille.
    /// </summary>
    public static IReadOnlyList<IPAddress> OrdonnerAdressesSntp(IReadOnlyList<IPAddress> adresses)
    {
        if (adresses.Count <= 1)
        {
            return adresses;
        }

        var ipv4 = new List<IPAddress>();
        var ipv6 = new List<IPAddress>();
        var autres = new List<IPAddress>();
        foreach (var adresse in adresses)
        {
            if (adresse.AddressFamily == AddressFamily.InterNetwork)
            {
                ipv4.Add(adresse);
            }
            else if (adresse.AddressFamily == AddressFamily.InterNetworkV6)
            {
                ipv6.Add(adresse);
            }
            else
            {
                autres.Add(adresse);
            }
        }

        ipv4.AddRange(ipv6);
        ipv4.AddRange(autres);
        return ipv4;
    }

    /// <summary>
    /// Région de <c>timeServersByRegion</c>, ou <c>null</c> si le fuseau
    /// n’est pas loin de la métropole. Accepte les identifiants Windows
    /// (Learn, Default Time Zones) et les équivalents IANA.
    /// Saint-Pierre : <c>Greenland Standard Time</c> (table Windows) et
    /// <c>Saint Pierre Standard Time</c> (Windows récent) restent hors liste.
    /// Polynésie : <c>Hawaiian Standard Time</c> ; fuseaux secondaires
    /// <c>Marquesas Standard Time</c> et <c>UTC-09</c> s’ils existent.
    /// Wallis : identifiant exact <c>UTC+12</c>.
    /// </summary>
    public static string? RegionDepuisFuseau(string? fuseauId)
    {
        if (string.IsNullOrWhiteSpace(fuseauId))
        {
            return null;
        }

        var id = fuseauId.Trim();
        if (EssayerRegion(id, out var region))
        {
            return region;
        }

        if (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var windows)
            && !string.IsNullOrWhiteSpace(windows)
            && EssayerRegion(windows, out region))
        {
            return region;
        }

        if (TimeZoneInfo.TryConvertWindowsIdToIanaId(id, out var iana)
            && !string.IsNullOrWhiteSpace(iana)
            && EssayerRegion(iana, out region))
        {
            return region;
        }

        return null;
    }

    public static bool EstProfilPareFeuUnique(int masque) => masque is 1 or 2 or 4;

    public static int ProfilDepuisCurrentProfileTypes(int masque) =>
        EstProfilPareFeuUnique(masque) ? masque : 0;

    public static bool SortieBloqueeParPareFeu(bool pareFeuActif, int actionSortie) =>
        pareFeuActif && actionSortie == ActionPareFeuBloquer;

    /// <summary>
    /// Port d’heure : 123 si vide ; sinon entier 1..65535. Jamais d’exception.
    /// </summary>
    public static bool TryLirePortHeure(string? texte, out int port)
    {
        port = PortHeureDefaut;
        if (string.IsNullOrWhiteSpace(texte))
        {
            return true;
        }

        if (!int.TryParse(texte.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var lu)
            || lu is < 1 or > 65535)
        {
            port = 0;
            return false;
        }

        port = lu;
        return true;
    }

    public static byte[] CreerRequeteSntp()
    {
        var paquet = new byte[48];
        paquet[0] = PremierOctetRequeteSntp;
        return paquet;
    }

    /// <summary>
    /// Réponse serveur RFC 4330 : longueur, Mode 4, VN 1..4, Stratum 1..15,
    /// LI ≠ 3, Transmit Timestamp non nul.
    /// </summary>
    public static bool ReponseSntpValide(ReadOnlySpan<byte> paquet)
    {
        if (paquet.Length < 48)
        {
            return false;
        }

        var li = (paquet[0] >> 6) & 0x03;
        var vn = (paquet[0] >> 3) & 0x07;
        var mode = paquet[0] & 0x07;
        var strate = paquet[1];
        if (mode != 4 || vn is < 1 or > 4 || strate is < 1 or > 15 || li == 3)
        {
            return false;
        }

        for (var i = 40; i < 48; i++)
        {
            if (paquet[i] != 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool EssayerRegion(string id, out string? region)
    {
        region = id switch
        {
            "Mauritius Standard Time" or "Indian/Reunion" => "reunion",
            "E. Africa Standard Time" or "Indian/Mayotte" => "mayotte",
            "SA Western Standard Time" or "America/Guadeloupe" or "America/Martinique" => "antilles",
            "SA Eastern Standard Time" or "America/Cayenne" => "guyane",
            "Hawaiian Standard Time"
                or "Central Pacific Standard Time"
                or "UTC+12"
                or "Marquesas Standard Time"
                or "UTC-09"
                or "Pacific/Tahiti"
                or "Pacific/Noumea"
                or "Pacific/Wallis"
                or "Pacific/Marquesas" => "pacifique",
            _ => null,
        };
        return region is not null;
    }
}
