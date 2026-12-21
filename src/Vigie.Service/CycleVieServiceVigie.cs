using System.ServiceProcess;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Windows.Win32;
using Windows.Win32.System.Services;

namespace Vigie.Service;

/// <summary>
/// Cycle de vie Windows : alimentation, arrêt et pré-arrêt, sans allonger
/// le délai d’extinction.
/// </summary>
public sealed class CycleVieServiceVigie : WindowsServiceLifetime
{
    private readonly CoordinateurService _coordinateur;
    private readonly ObservateurAlimentation _observateur;

    public CycleVieServiceVigie(
        IHostEnvironment environment,
        IHostApplicationLifetime applicationLifetime,
        ILoggerFactory loggerFactory,
        IOptions<HostOptions> optionsAccessor,
        IOptions<WindowsServiceLifetimeOptions> windowsServiceOptionsAccessor,
        CoordinateurService coordinateur,
        ObservateurAlimentation observateur)
        : base(environment, applicationLifetime, loggerFactory, optionsAccessor, windowsServiceOptionsAccessor)
    {
        _coordinateur = coordinateur;
        _observateur = observateur;
        CanHandlePowerEvent = true;
        CanShutdown = true;
    }

    protected override void OnStart(string[] args)
    {
        base.OnStart(args);
        AccepterPreArret();
    }

    protected override bool OnPowerEvent(PowerBroadcastStatus powerStatus) =>
        _observateur.TraiterDiffusion(powerStatus);

    protected override void OnStop()
    {
        _coordinateur.MarquerArretPropre();
        base.OnStop();
    }

    protected override void OnShutdown()
    {
        _observateur.SignalerArret();
        _coordinateur.MarquerArretPropre();
        base.OnShutdown();
    }

    protected override void OnCustomCommand(int command)
    {
        if (command == (int)PInvoke.SERVICE_CONTROL_PRESHUTDOWN)
        {
            _observateur.SignalerArret();
            _coordinateur.MarquerArretPropre();
            OnShutdown();
            return;
        }

        base.OnCustomCommand(command);
    }

    private void AccepterPreArret()
    {
        try
        {
            var statut = new SERVICE_STATUS
            {
                dwServiceType = ENUM_SERVICE_TYPE.SERVICE_WIN32_OWN_PROCESS,
                dwCurrentState = SERVICE_STATUS_CURRENT_STATE.SERVICE_RUNNING,
                dwControlsAccepted = (uint)(PInvoke.SERVICE_ACCEPT_STOP
                    | PInvoke.SERVICE_ACCEPT_SHUTDOWN
                    | PInvoke.SERVICE_ACCEPT_POWEREVENT
                    | PInvoke.SERVICE_ACCEPT_PRESHUTDOWN),
            };
            var handle = new SERVICE_STATUS_HANDLE(ServiceHandle);
            if (!PInvoke.SetServiceStatus(handle, in statut))
            {
                _coordinateur.Magasin?.Journal.Noter("Pre-arret non enregistre.");
            }
        }
        catch (Exception)
        {
            _coordinateur.Magasin?.Journal.Noter("Pre-arret non enregistre.");
        }
    }
}
