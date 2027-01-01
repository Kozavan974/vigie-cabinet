using Vigie.Core.Faits;
using Windows.Win32;
using Windows.Win32.System.Services;

namespace Vigie.Service.Faits;

/// <summary>
/// Services FDResPub et SSDPSRV, lecture seule.
/// </summary>
public sealed class ServicesDecouverteWindows : ISondeServicesDecouverte
{
    public LectureServicesDecouverte Lire()
    {
        try
        {
            using var scm = PInvoke.OpenSCManager(null, null, PInvoke.SC_MANAGER_CONNECT);
            if (scm.IsInvalid)
            {
                return new LectureServicesDecouverte { AccesScmEchoue = true };
            }

            var fd = LireService(scm, "FDResPub");
            var ssdp = LireService(scm, "SSDPSRV");
            return new LectureServicesDecouverte
            {
                FdResPubPresent = fd.Present,
                FdResPubDemarre = fd.Demarre,
                SsdpSrvPresent = ssdp.Present,
                SsdpSrvDemarre = ssdp.Demarre,
            };
        }
        catch (Exception)
        {
            return new LectureServicesDecouverte { AccesScmEchoue = true };
        }
    }

    private static (bool Present, bool Demarre) LireService(CloseServiceHandleSafeHandle scm, string nom)
    {
        using var service = PInvoke.OpenService(scm, nom, PInvoke.SERVICE_QUERY_STATUS);
        if (service.IsInvalid)
        {
            return (false, false);
        }

        SERVICE_STATUS statut = default;
        if (!PInvoke.QueryServiceStatus(service, out statut))
        {
            return (true, false);
        }

        return (true, statut.dwCurrentState == SERVICE_STATUS_CURRENT_STATE.SERVICE_RUNNING);
    }
}
