using System.Net;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.NetworkManagement.IpHelper;
using Windows.Win32.NetworkManagement.Ndis;
using Windows.Win32.Networking.WinSock;

namespace Vigie.Service.Faits;

/// <summary>
/// Route par défaut IPv4, adresse et préfixe de l’interface, GUID d’adaptateur.
/// </summary>
internal static class ReseauActifWindows
{
    private const uint ErrorBufferOverflow = 111;

    public static LectureReseauActif Lire()
    {
        var lecture = new LectureReseauActif();
        unsafe
        {
            MIB_IPFORWARD_TABLE2* table = null;
            try
            {
                var err = PInvoke.GetIpForwardTable2(ADDRESS_FAMILY.AF_INET, &table);
                if (err != WIN32_ERROR.NO_ERROR || table is null)
                {
                    return lecture;
                }

                uint meilleurMetric = uint.MaxValue;
                uint ifIndex = 0;
                var n = (int)table->NumEntries;
                for (var i = 0; i < n; i++)
                {
                    var row = table->Table[i];
                    if (row.DestinationPrefix.PrefixLength != 0)
                    {
                        continue;
                    }

                    if (row.Metric < meilleurMetric)
                    {
                        meilleurMetric = row.Metric;
                        ifIndex = row.InterfaceIndex;
                    }
                }

                if (ifIndex == 0)
                {
                    return lecture;
                }

                lecture.IfIndex = ifIndex;
                CompleterAdaptateur(ifIndex, lecture);
                CompleterGuid(ifIndex, lecture);
                return lecture;
            }
            catch (Exception)
            {
                return lecture;
            }
            finally
            {
                if (table is not null)
                {
                    PInvoke.FreeMibTable(table);
                }
            }
        }
    }

    private static unsafe void CompleterAdaptateur(uint ifIndex, LectureReseauActif lecture)
    {
        uint taille = 15000;
        var tampon = new byte[taille];
        uint err;
        fixed (byte* p = tampon)
        {
            err = PInvoke.GetAdaptersAddresses(
                (uint)ADDRESS_FAMILY.AF_INET,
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
                    (uint)ADDRESS_FAMILY.AF_INET,
                    0,
                    null,
                    (IP_ADAPTER_ADDRESSES_LH*)p,
                    &taille);
            }
        }

        if (err != 0)
        {
            return;
        }

        fixed (byte* p = tampon)
        {
            for (var adapt = (IP_ADAPTER_ADDRESSES_LH*)p; adapt is not null; adapt = adapt->Next)
            {
                if (adapt->IfIndex != ifIndex)
                {
                    continue;
                }

                for (var uni = adapt->FirstUnicastAddress; uni is not null; uni = uni->Next)
                {
                    var sa = uni->Address.lpSockaddr;
                    if (sa is null || sa->sa_family != ADDRESS_FAMILY.AF_INET)
                    {
                        continue;
                    }

                    var sin = (SOCKADDR_IN*)sa;
                    lecture.AdresseLocale = new IPAddress(sin->sin_addr.S_un.S_addr).ToString();
                    lecture.Prefixe = uni->OnLinkPrefixLength == 0 ? 24 : (int)uni->OnLinkPrefixLength;
                    return;
                }
            }
        }
    }

    private static unsafe void CompleterGuid(uint ifIndex, LectureReseauActif lecture)
    {
        NET_LUID_LH luid = default;
        if (PInvoke.ConvertInterfaceIndexToLuid(ifIndex, &luid) != WIN32_ERROR.NO_ERROR)
        {
            return;
        }

        Guid guid = default;
        if (PInvoke.ConvertInterfaceLuidToGuid(&luid, &guid) != WIN32_ERROR.NO_ERROR)
        {
            return;
        }

        lecture.Adaptateur = guid;
    }
}

internal sealed class LectureReseauActif
{
    public uint IfIndex { get; set; }

    public string? AdresseLocale { get; set; }

    public int Prefixe { get; set; } = 24;

    public Guid Adaptateur { get; set; }
}
