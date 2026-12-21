using Microsoft.Win32.SafeHandles;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security;

namespace Vigie.Service.Installation;

/// <summary>
/// Jeton élevé du processus courant (OpenProcessToken + TokenElevation).
/// </summary>
public sealed class ElevationProcessusWindows : IElevationProcessus
{
    public bool EstEleve()
    {
        using var processus = new HandleProcessus(PInvoke.GetCurrentProcess());
        SafeFileHandle? jeton = null;
        try
        {
            if (!PInvoke.OpenProcessToken(
                    processus,
                    TOKEN_ACCESS_MASK.TOKEN_QUERY,
                    out jeton))
            {
                return false;
            }

            TOKEN_ELEVATION elevation = default;
            uint taille = 0;
            unsafe
            {
                if (!PInvoke.GetTokenInformation(
                        jeton,
                        TOKEN_INFORMATION_CLASS.TokenElevation,
                        &elevation,
                        (uint)sizeof(TOKEN_ELEVATION),
                        out taille))
                {
                    return false;
                }
            }

            return elevation.TokenIsElevated != 0;
        }
        finally
        {
            jeton?.Dispose();
        }
    }

    /// <summary>
    /// Pseudo-handle du processus courant : ne pas le fermer.
    /// </summary>
    private sealed class HandleProcessus : SafeHandleZeroOrMinusOneIsInvalid
    {
        public HandleProcessus(HANDLE handle)
            : base(ownsHandle: false)
        {
            SetHandle((nint)handle);
        }

        protected override bool ReleaseHandle() => true;
    }
}
