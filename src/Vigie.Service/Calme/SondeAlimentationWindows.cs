using Windows.Win32;
using Windows.Win32.System.Power;

namespace Vigie.Service.Calme;

public sealed class SondeAlimentationWindows : IAlimentationSecteur
{
    public bool SurBatterie()
    {
        try
        {
            if (!PInvoke.GetSystemPowerStatus(out SYSTEM_POWER_STATUS statut))
            {
                return false;
            }

            return EstHorsSecteur(statut.ACLineStatus);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Seul l'état batterie explicite (0) bloque. 1 = secteur, 255 = inconnu.
    /// </summary>
    internal static bool EstHorsSecteur(byte acLineStatus) => acLineStatus == 0;
}
