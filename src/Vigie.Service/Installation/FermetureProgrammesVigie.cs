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

    public static void DemanderFermeture()
    {
        DemanderFermetureTray();
        foreach (var processus in Process.GetProcessesByName("Vigie.App"))
        {
            try
            {
                if (processus.Id != Environment.ProcessId)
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

        AttendreSortie("Vigie.Tray", TimeSpan.FromSeconds(4));
        AttendreSortieSaufSoi("Vigie.App", TimeSpan.FromSeconds(4));
    }

    private static void DemanderFermetureTray()
    {
        unsafe
        {
            fixed (char* classe = ClasseFenetreTray)
            {
                var fenetre = PInvoke.FindWindow(classe, null);
                if (!fenetre.IsNull)
                {
                    PInvoke.PostMessage(fenetre, PInvoke.WM_CLOSE, 0, 0);
                }
            }
        }
    }

    private static void AttendreSortie(string nom, TimeSpan delai)
    {
        foreach (var processus in Process.GetProcessesByName(nom))
        {
            try
            {
                processus.WaitForExit((int)delai.TotalMilliseconds);
            }
            catch (Exception)
            {
            }
            finally
            {
                processus.Dispose();
            }
        }
    }

    private static void AttendreSortieSaufSoi(string nom, TimeSpan delai)
    {
        foreach (var processus in Process.GetProcessesByName(nom))
        {
            try
            {
                if (processus.Id != Environment.ProcessId)
                {
                    processus.WaitForExit((int)delai.TotalMilliseconds);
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
    }
}
