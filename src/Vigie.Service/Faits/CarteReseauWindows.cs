using System.Net;
using Vigie.Core.Faits;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.NetworkManagement.IpHelper;
using Windows.Win32.NetworkManagement.Ndis;
using Windows.Win32.Networking.WinSock;

namespace Vigie.Service.Faits;

/// <summary>
/// Carte du réseau actif : route vers le serveur, route par défaut, ou Tailscale.
/// </summary>
public sealed class CarteReseauWindows : ISondeCarteReseau
{
    private const uint ErrorBufferOverflow = 111;
    private const uint IfTypePpp = 23;
    private const uint IfTypeTunnel = 131;
    private const uint IfTypePropVirtual = 53;

    public LectureCarteReseau LireRouteParDefaut()
    {
        var defaut = ReseauActifWindows.Lire();
        if (defaut.IfIndex == 0)
        {
            return new LectureCarteReseau();
        }

        return LireAdaptateur(defaut.IfIndex);
    }

    public LectureCarteReseau LireRouteVers(IPAddress destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        unsafe
        {
            SOCKADDR_INET dest = default;
            SOCKADDR_INET source = default;
            MIB_IPFORWARD_ROW2 route = default;
            if (destination.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                dest.si_family = ADDRESS_FAMILY.AF_INET;
                dest.Ipv4.sin_family = ADDRESS_FAMILY.AF_INET;
                var octets = destination.GetAddressBytes();
                dest.Ipv4.sin_addr.S_un.S_addr = (uint)(octets[0] | (octets[1] << 8) | (octets[2] << 16) | (octets[3] << 24));
            }
            else if (destination.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
            {
                dest.si_family = ADDRESS_FAMILY.AF_INET6;
                dest.Ipv6.sin6_family = ADDRESS_FAMILY.AF_INET6;
                var octets = destination.GetAddressBytes();
                for (var i = 0; i < 16 && i < octets.Length; i++)
                {
                    dest.Ipv6.sin6_addr.u.Byte[i] = octets[i];
                }
            }
            else
            {
                return new LectureCarteReseau();
            }

            var err = PInvoke.GetBestRoute2(null, 0, null, &dest, 0, &route, &source);
            if (err != WIN32_ERROR.NO_ERROR || route.InterfaceIndex == 0)
            {
                return new LectureCarteReseau();
            }

            return LireAdaptateur(route.InterfaceIndex);
        }
    }

    public LectureCarteReseau LireCarteTailscale()
    {
        foreach (var adapt in EnumererAdaptateurs())
        {
            if (!adapt.Tailscale)
            {
                continue;
            }

            return adapt;
        }

        return new LectureCarteReseau();
    }

    private static LectureCarteReseau LireAdaptateur(uint ifIndex)
    {
        foreach (var adapt in EnumererAdaptateurs())
        {
            if (adapt.IfIndex == ifIndex)
            {
                return adapt;
            }
        }

        return new LectureCarteReseau { Trouvee = true, Connectee = false, IfIndex = ifIndex };
    }

    private static List<LectureCarteReseau> EnumererAdaptateurs()
    {
        var liste = new List<LectureCarteReseau>();
        uint taille = 15000;
        var tampon = new byte[taille];
        uint err;
        unsafe
        {
            fixed (byte* p = tampon)
            {
                err = PInvoke.GetAdaptersAddresses(
                    (uint)ADDRESS_FAMILY.AF_UNSPEC,
                    0,
                    null,
                    (IP_ADAPTER_ADDRESSES_LH*)p,
                    &taille);
            }

            if (err == ErrorBufferOverflow)
            {
                tampon = new byte[taille];
                fixed (byte* p = tampon)
                {
                    err = PInvoke.GetAdaptersAddresses(
                        (uint)ADDRESS_FAMILY.AF_UNSPEC,
                        0,
                        null,
                        (IP_ADAPTER_ADDRESSES_LH*)p,
                        &taille);
                }
            }

            if (err != 0)
            {
                return liste;
            }

            fixed (byte* p = tampon)
            {
                for (var adapt = (IP_ADAPTER_ADDRESSES_LH*)p; adapt is not null; adapt = adapt->Next)
                {
                    var nom = adapt->FriendlyName.ToString() ?? "";
                    var description = adapt->Description.ToString() ?? "";
                    if (nom.Contains("Hyper-V", StringComparison.OrdinalIgnoreCase)
                        || description.Contains("Hyper-V", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var tailscale = EstTailscale(adapt, nom, description);
                    var type = adapt->IfType;
                    if (!tailscale && (type == IfTypePpp || type == IfTypeTunnel || type == IfTypePropVirtual))
                    {
                        continue;
                    }

                    var connectee = adapt->OperStatus == IF_OPER_STATUS.IfOperStatusUp;
                    liste.Add(new LectureCarteReseau
                    {
                        Trouvee = true,
                        Connectee = connectee,
                        IfIndex = adapt->IfIndex,
                        Adaptateur = LireGuid(adapt->IfIndex),
                        Tailscale = tailscale,
                    });
                }
            }
        }

        return liste;
    }

    private static unsafe bool EstTailscale(IP_ADAPTER_ADDRESSES_LH* adapt, string nom, string description)
    {
        if (nom.Contains("Tailscale", StringComparison.OrdinalIgnoreCase)
            || description.Contains("Tailscale", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        for (var uni = adapt->FirstUnicastAddress; uni is not null; uni = uni->Next)
        {
            var sa = uni->Address.lpSockaddr;
            if (sa is null || sa->sa_family != ADDRESS_FAMILY.AF_INET)
            {
                continue;
            }

            var sin = (SOCKADDR_IN*)sa;
            var ip = new IPAddress(sin->sin_addr.S_un.S_addr);
            var octets = ip.GetAddressBytes();
            if (octets.Length == 4 && octets[0] == 100 && octets[1] >= 64 && octets[1] <= 127)
            {
                return true;
            }
        }

        return false;
    }

    private static unsafe Guid LireGuid(uint ifIndex)
    {
        NET_LUID_LH luid = default;
        if (PInvoke.ConvertInterfaceIndexToLuid(ifIndex, &luid) != WIN32_ERROR.NO_ERROR)
        {
            return Guid.Empty;
        }

        Guid guid = default;
        if (PInvoke.ConvertInterfaceLuidToGuid(&luid, &guid) != WIN32_ERROR.NO_ERROR)
        {
            return Guid.Empty;
        }

        return guid;
    }
}
