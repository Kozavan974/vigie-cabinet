using Windows.Win32;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace Vigie.Tray;

/// <summary>
/// Inactivité de la session courante et plein écran, sans WPF.
/// </summary>
internal static class MesureSession
{
    public static int InactifDepuisSecondes()
    {
        var info = new LASTINPUTINFO
        {
            cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<LASTINPUTINFO>(),
        };
        if (!PInvoke.GetLastInputInfo(ref info))
        {
            return 0;
        }

        var ecartMs = unchecked((uint)Environment.TickCount64 - info.dwTime);
        return (int)(ecartMs / 1000);
    }

    public static bool PleinEcran()
    {
        var hr = PInvoke.SHQueryUserNotificationState(out var etat);
        if (hr.Failed)
        {
            return false;
        }

        return etat is QUERY_USER_NOTIFICATION_STATE.QUNS_BUSY
            or QUERY_USER_NOTIFICATION_STATE.QUNS_RUNNING_D3D_FULL_SCREEN;
    }
}
