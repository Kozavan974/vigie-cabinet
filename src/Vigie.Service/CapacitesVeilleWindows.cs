using Windows.Win32;
using Windows.Win32.System.Power;

namespace Vigie.Service;

public sealed class CapacitesVeilleWindows : ICapacitesVeille
{
    public bool EstVeilleModerne()
    {
        try
        {
            unsafe
            {
                SYSTEM_POWER_CAPABILITIES capacites = default;
                var statut = PInvoke.CallNtPowerInformation(
                    POWER_INFORMATION_LEVEL.SystemPowerCapabilities,
                    null,
                    0,
                    &capacites,
                    (uint)sizeof(SYSTEM_POWER_CAPABILITIES));
                if (statut != 0)
                {
                    return false;
                }

                return capacites.AoAc;
            }
        }
        catch (Exception)
        {
            return false;
        }
    }
}
