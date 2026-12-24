using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.System.Services;

namespace Vigie.Service.Installation;

/// <summary>
/// Service Vigie via le gestionnaire de services (jamais sc.exe).
/// LocalSystem, démarrage automatique non différé, récupération 3 × 60 s / 86 400 s.
/// </summary>
public sealed class GestionnaireServiceWindows : IGestionnaireServiceWindows
{
    public void CreerEtConfigurer(string cheminExecutable)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cheminExecutable);
        using var scm = PInvoke.OpenSCManager(
            null,
            null,
            PInvoke.SC_MANAGER_CONNECT | PInvoke.SC_MANAGER_CREATE_SERVICE);
        if (scm.IsInvalid)
        {
            throw new InvalidOperationException("Gestionnaire de services inaccessible.");
        }

        var service = PInvoke.CreateService(
            scm,
            LimitesInstallation.NomService,
            LimitesInstallation.NomAfficheService,
            PInvoke.SERVICE_ALL_ACCESS,
            ENUM_SERVICE_TYPE.SERVICE_WIN32_OWN_PROCESS,
            SERVICE_START_TYPE.SERVICE_AUTO_START,
            SERVICE_ERROR.SERVICE_ERROR_NORMAL,
            "\"" + cheminExecutable + "\"");
        if (service.IsInvalid)
        {
            service.Dispose();
            service = PInvoke.OpenService(
                scm,
                LimitesInstallation.NomService,
                PInvoke.SERVICE_ALL_ACCESS);
        }

        if (service.IsInvalid)
        {
            service.Dispose();
            throw new InvalidOperationException("Creation du service impossible.");
        }

        using (service)
        {
            ConfigurerDemarrageNonDiffere(service);
            ConfigurerRecuperation(service);
        }
    }

    public void Demarrer()
    {
        AvecService(PInvoke.SERVICE_START | PInvoke.SERVICE_QUERY_STATUS, service =>
        {
            if (!PInvoke.StartService(service))
            {
                var etat = LireStatut(service);
                if (etat != SERVICE_STATUS_CURRENT_STATE.SERVICE_RUNNING
                    && etat != SERVICE_STATUS_CURRENT_STATE.SERVICE_START_PENDING)
                {
                    throw new InvalidOperationException("Demarrage du service impossible.");
                }
            }

            AttendreMarche(service);
        });
    }

    public void Arreter()
    {
        AvecService(PInvoke.SERVICE_STOP | PInvoke.SERVICE_QUERY_STATUS, service =>
        {
            PInvoke.ControlService(service, PInvoke.SERVICE_CONTROL_STOP, out _);
            AttendreArret(service);
        }, ignorerAbsent: true);
    }

    public void Supprimer()
    {
        AvecService(PInvoke.SERVICE_ALL_ACCESS, service =>
        {
            PInvoke.ControlService(service, PInvoke.SERVICE_CONTROL_STOP, out _);
            AttendreArret(service);
            PInvoke.DeleteService(service);
        }, ignorerAbsent: true);
    }

    public EtatServiceWindows LireEtat()
    {
        using var scm = PInvoke.OpenSCManager(null, null, PInvoke.SC_MANAGER_CONNECT);
        if (scm.IsInvalid)
        {
            return new EtatServiceWindows();
        }

        using var service = PInvoke.OpenService(
            scm,
            LimitesInstallation.NomService,
            PInvoke.SERVICE_QUERY_CONFIG | PInvoke.SERVICE_QUERY_STATUS);
        if (service.IsInvalid)
        {
            return new EtatServiceWindows();
        }

        var config = LireConfig(service);
        var statut = LireStatut(service);
        var differe = LireDiffere(service);
        var recovery = LireRecuperation(service);
        var compte = config.Compte;
        return new EtatServiceWindows
        {
            Existe = true,
            LocalSystem = compte is "LocalSystem" or @"NT AUTHORITY\SYSTEM" or "LocalSystem ",
            DemarrageAutomatiqueNonDiffere =
                config.StartType == SERVICE_START_TYPE.SERVICE_AUTO_START && !differe,
            RecuperationConfiguree = recovery,
            EnMarche = statut == SERVICE_STATUS_CURRENT_STATE.SERVICE_RUNNING,
        };
    }

    private static void ConfigurerDemarrageNonDiffere(CloseServiceHandleSafeHandle service)
    {
        var info = new SERVICE_DELAYED_AUTO_START_INFO { fDelayedAutostart = false };
        unsafe
        {
            if (!PInvoke.ChangeServiceConfig2W(
                    service,
                    SERVICE_CONFIG.SERVICE_CONFIG_DELAYED_AUTO_START_INFO,
                    &info))
            {
                throw new InvalidOperationException("Demarrage non differe non configure.");
            }
        }
    }

    private static void ConfigurerRecuperation(CloseServiceHandleSafeHandle service)
    {
        var actions = new SC_ACTION[LimitesInstallation.RecuperationNombreActions];
        for (var i = 0; i < actions.Length; i++)
        {
            actions[i] = new SC_ACTION
            {
                Type = SC_ACTION_TYPE.SC_ACTION_RESTART,
                Delay = (uint)(LimitesInstallation.RecuperationDelaiSecondes * 1000),
            };
        }

        unsafe
        {
            fixed (SC_ACTION* pActions = actions)
            {
                var fa = new SERVICE_FAILURE_ACTIONSW
                {
                    dwResetPeriod = (uint)LimitesInstallation.RecuperationResetSecondes,
                    cActions = (uint)actions.Length,
                    lpsaActions = pActions,
                };
                if (!PInvoke.ChangeServiceConfig2W(
                        service,
                        SERVICE_CONFIG.SERVICE_CONFIG_FAILURE_ACTIONS,
                        &fa))
                {
                    throw new InvalidOperationException("Recuperation du service non configuree.");
                }
            }
        }
    }

    private static bool LireDiffere(CloseServiceHandleSafeHandle service)
    {
        uint besoin = 0;
        unsafe
        {
            PInvoke.QueryServiceConfig2W(
                service,
                SERVICE_CONFIG.SERVICE_CONFIG_DELAYED_AUTO_START_INFO,
                null,
                0,
                out besoin);
        }

        if (besoin < (uint)Marshal.SizeOf<SERVICE_DELAYED_AUTO_START_INFO>())
        {
            return false;
        }

        var tampon = new byte[besoin];
        unsafe
        {
            fixed (byte* p = tampon)
            {
                if (!PInvoke.QueryServiceConfig2W(
                        service,
                        SERVICE_CONFIG.SERVICE_CONFIG_DELAYED_AUTO_START_INFO,
                        p,
                        besoin,
                        out _))
                {
                    return false;
                }

                return ((SERVICE_DELAYED_AUTO_START_INFO*)p)->fDelayedAutostart;
            }
        }
    }

    private static bool LireRecuperation(CloseServiceHandleSafeHandle service)
    {
        uint besoin = 0;
        unsafe
        {
            PInvoke.QueryServiceConfig2W(
                service,
                SERVICE_CONFIG.SERVICE_CONFIG_FAILURE_ACTIONS,
                null,
                0,
                out besoin);
        }

        if (besoin < (uint)Marshal.SizeOf<SERVICE_FAILURE_ACTIONSW>())
        {
            return false;
        }

        var tampon = new byte[besoin];
        unsafe
        {
            fixed (byte* p = tampon)
            {
                if (!PInvoke.QueryServiceConfig2W(
                        service,
                        SERVICE_CONFIG.SERVICE_CONFIG_FAILURE_ACTIONS,
                        p,
                        besoin,
                        out _))
                {
                    return false;
                }

                var fa = *(SERVICE_FAILURE_ACTIONSW*)p;
                if (fa.cActions < LimitesInstallation.RecuperationNombreActions || fa.lpsaActions is null)
                {
                    return false;
                }

                if (fa.dwResetPeriod != (uint)LimitesInstallation.RecuperationResetSecondes)
                {
                    return false;
                }

                for (var i = 0; i < LimitesInstallation.RecuperationNombreActions; i++)
                {
                    var action = fa.lpsaActions[i];
                    if (action.Type != SC_ACTION_TYPE.SC_ACTION_RESTART
                        || action.Delay != (uint)(LimitesInstallation.RecuperationDelaiSecondes * 1000))
                    {
                        return false;
                    }
                }

                return true;
            }
        }
    }

    private static (SERVICE_START_TYPE StartType, string Compte) LireConfig(CloseServiceHandleSafeHandle service)
    {
        uint besoin = 0;
        unsafe
        {
            PInvoke.QueryServiceConfig(service, null, 0, out besoin);
        }

        if (besoin == 0)
        {
            return (SERVICE_START_TYPE.SERVICE_DEMAND_START, "");
        }

        var tampon = new byte[besoin];
        unsafe
        {
            fixed (byte* p = tampon)
            {
                if (!PInvoke.QueryServiceConfig(
                        service,
                        (QUERY_SERVICE_CONFIGW*)p,
                        besoin,
                        out _))
                {
                    return (SERVICE_START_TYPE.SERVICE_DEMAND_START, "");
                }

                var cfg = *(QUERY_SERVICE_CONFIGW*)p;
                var compte = cfg.lpServiceStartName.ToString() ?? "";
                return (cfg.dwStartType, compte);
            }
        }
    }

    private static void AttendreMarche(CloseServiceHandleSafeHandle service)
    {
        // StartService revient dès que ServiceMain existe ; la vérification exige RUNNING.
        var limite = TimeProvider.System.GetUtcNow().AddSeconds(30);
        while (TimeProvider.System.GetUtcNow() < limite)
        {
            var etat = LireStatut(service);
            if (etat == SERVICE_STATUS_CURRENT_STATE.SERVICE_RUNNING)
            {
                return;
            }

            if (etat == SERVICE_STATUS_CURRENT_STATE.SERVICE_STOPPED)
            {
                throw new InvalidOperationException("Demarrage du service impossible.");
            }

            Thread.Sleep(200);
        }

        throw new InvalidOperationException("Demarrage du service trop long.");
    }

    private static void AttendreArret(CloseServiceHandleSafeHandle service)
    {
        var limite = TimeProvider.System.GetUtcNow().AddSeconds(30);
        while (TimeProvider.System.GetUtcNow() < limite)
        {
            var etat = LireStatut(service);
            if (etat == SERVICE_STATUS_CURRENT_STATE.SERVICE_STOPPED)
            {
                return;
            }

            Thread.Sleep(200);
        }
    }

    private static SERVICE_STATUS_CURRENT_STATE LireStatut(CloseServiceHandleSafeHandle service)
    {
        if (!PInvoke.QueryServiceStatus(service, out var statut))
        {
            return SERVICE_STATUS_CURRENT_STATE.SERVICE_STOPPED;
        }

        return statut.dwCurrentState;
    }

    private static void AvecService(
        uint acces,
        Action<CloseServiceHandleSafeHandle> action,
        bool ignorerAbsent = false)
    {
        using var scm = PInvoke.OpenSCManager(null, null, PInvoke.SC_MANAGER_CONNECT);
        if (scm.IsInvalid)
        {
            if (ignorerAbsent)
            {
                return;
            }

            throw new InvalidOperationException("Gestionnaire de services inaccessible.");
        }

        using var service = PInvoke.OpenService(scm, LimitesInstallation.NomService, acces);
        if (service.IsInvalid)
        {
            if (ignorerAbsent)
            {
                return;
            }

            throw new InvalidOperationException("Service introuvable.");
        }

        action(service);
    }
}
