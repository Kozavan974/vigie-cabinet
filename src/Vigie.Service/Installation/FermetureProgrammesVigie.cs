using System.Diagnostics;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace Vigie.Service.Installation;

/// <summary>
/// Demande la fermeture de l’icône et de la fenêtre, sans forcer l’arrêt des processus.
/// </summary>
public static class FermetureProgrammesVigie
{
    public const string ClasseFenetreTray = "Vigie.Tray.Fenetre";

    public static readonly TimeSpan DelaiParDefaut = TimeSpan.FromSeconds(8);

    public static bool DemanderFermeture(TimeSpan? delai = null, int? pidCourant = null)
    {
        var pid = pidCourant ?? Environment.ProcessId;
        var delaiEffectif = delai ?? DelaiParDefaut;
        DemanderFermetureTray();
        foreach (var processus in Process.GetProcessesByName("Vigie.App"))
        {
            try
            {
                if (DoitFermer(processus.Id, pid))
                {
                    processus.CloseMainWindow();
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                processus.Dispose();
            }
        }

        return AttendreSortie(delaiEffectif, pid);
    }

    internal static bool DoitFermer(int pid, int pidCourant) => pid != pidCourant;

    internal static IReadOnlyList<int> PidsAFermer(IEnumerable<int> pids, int pidCourant) =>
        pids.Where(p => DoitFermer(p, pidCourant)).ToArray();

    private static void DemanderFermetureTray()
    {
        unsafe
        {
            fixed (char* classe = ClasseFenetreTray)
            {
                for (var i = 0; i < 32; i++)
                {
                    var fenetre = PInvoke.FindWindow(classe, null);
                    if (fenetre.IsNull)
                    {
                        return;
                    }

                    PInvoke.PostMessage(fenetre, PInvoke.WM_CLOSE, 0, 0);
                    Thread.Sleep(50);
                }
            }
        }
    }

    private static bool AttendreSortie(TimeSpan delai, int pidCourant)
    {
        var fin = DateTime.UtcNow + delai;
        while (DateTime.UtcNow < fin)
        {
            if (!Reste("Vigie.Tray", pidCourant, ignorerSoi: false)
                && !Reste("Vigie.App", pidCourant, ignorerSoi: true))
            {
                return true;
            }

            Thread.Sleep(200);
        }

        return !Reste("Vigie.Tray", pidCourant, ignorerSoi: false)
            && !Reste("Vigie.App", pidCourant, ignorerSoi: true);
    }

    private static bool Reste(string nom, int pidCourant, bool ignorerSoi)
    {
        foreach (var processus in Process.GetProcessesByName(nom))
        {
            try
            {
                if (!ignorerSoi || DoitFermer(processus.Id, pidCourant))
                {
                    return true;
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                processus.Dispose();
            }
        }

        return false;
    }
}
