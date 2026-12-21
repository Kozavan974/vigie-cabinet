using Windows.Win32;
using Windows.Win32.System.Threading;

namespace Vigie.Service;

/// <summary>
/// Priorité basse, mode arrière-plan et EcoQoS. Un échec est journalisé plus tard,
/// jamais fatal, y compris hors service Windows.
/// </summary>
public static class PrioriteBasse
{
    public static bool DerniereApplicationReussie { get; private set; }

    public static void Appliquer()
    {
        var reussi = true;
        try
        {
            var processus = PInvoke.GetCurrentProcess();
            if (!PInvoke.SetPriorityClass(processus, PROCESS_CREATION_FLAGS.BELOW_NORMAL_PRIORITY_CLASS))
            {
                reussi = false;
            }

            if (!PInvoke.SetPriorityClass(processus, PROCESS_CREATION_FLAGS.PROCESS_MODE_BACKGROUND_BEGIN))
            {
                reussi = false;
            }

            if (OperatingSystem.IsWindowsVersionAtLeast(8))
            {
                unsafe
                {
                    var throttling = new PROCESS_POWER_THROTTLING_STATE
                    {
                        Version = PInvoke.PROCESS_POWER_THROTTLING_CURRENT_VERSION,
                        ControlMask = PInvoke.PROCESS_POWER_THROTTLING_EXECUTION_SPEED,
                        StateMask = PInvoke.PROCESS_POWER_THROTTLING_EXECUTION_SPEED,
                    };
                    if (!PInvoke.SetProcessInformation(
                            processus,
                            PROCESS_INFORMATION_CLASS.ProcessPowerThrottling,
                            &throttling,
                            (uint)sizeof(PROCESS_POWER_THROTTLING_STATE)))
                    {
                        reussi = false;
                    }
                }
            }
            else
            {
                reussi = false;
            }
        }
        catch (Exception)
        {
            reussi = false;
        }

        DerniereApplicationReussie = reussi;
    }
}
