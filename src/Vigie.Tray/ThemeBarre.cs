using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Registry;

namespace Vigie.Tray;

/// <summary>
/// Thème de la barre des tâches : SystemUsesLightTheme.
/// </summary>
internal static class ThemeBarre
{
    public static bool BarreClaire()
    {
        uint valeur = 1;
        uint taille = sizeof(uint);
        REG_VALUE_TYPE type;
        Span<byte> tampon = stackalloc byte[sizeof(uint)];
        using var racine = new HandleRegistre(unchecked((nint)0x80000001));
        var statut = PInvoke.RegGetValue(
            racine,
            "Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize",
            "SystemUsesLightTheme",
            REG_ROUTINE_FLAGS.RRF_RT_REG_DWORD,
            out type,
            tampon,
            ref taille);
        if (statut != WIN32_ERROR.ERROR_SUCCESS || taille < sizeof(uint))
        {
            return true;
        }

        valeur = MemoryMarshal.Read<uint>(tampon);
        return valeur != 0;
    }

    private sealed class HandleRegistre : SafeHandleZeroOrMinusOneIsInvalid
    {
        public HandleRegistre(nint valeur)
            : base(ownsHandle: false)
        {
            SetHandle(valeur);
        }

        protected override bool ReleaseHandle() => true;
    }
}
