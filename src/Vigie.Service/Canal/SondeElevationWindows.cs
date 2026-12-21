using Microsoft.Win32.SafeHandles;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security;

namespace Vigie.Service.Canal;

/// <summary>
/// Jeton élevé de l’appelant, dans le même échange. L’appartenance au groupe
/// Administrateurs ne suffit pas.
/// </summary>
public sealed class SondeElevationWindows : ISondeElevation
{
    public bool JetonEleve(nint handleCanal)
    {
        var tuyau = new HANDLE(handleCanal);
        if (!PInvoke.ImpersonateNamedPipeClient(tuyau))
        {
            return false;
        }

            SafeFileHandle? jeton = null;
        try
        {
            using var fil = new HandleFil(PInvoke.GetCurrentThread());
            if (!PInvoke.OpenThreadToken(fil, TOKEN_ACCESS_MASK.TOKEN_QUERY, true, out jeton))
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
            PInvoke.RevertToSelf();
        }
    }

    private sealed class HandleFil : SafeHandleZeroOrMinusOneIsInvalid
    {
        public HandleFil(HANDLE handle)
            : base(ownsHandle: false)
        {
            SetHandle((nint)handle);
        }

        protected override bool ReleaseHandle() => true;
    }
}
