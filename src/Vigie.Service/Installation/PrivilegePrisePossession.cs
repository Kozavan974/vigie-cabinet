using Microsoft.Win32.SafeHandles;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security;

namespace Vigie.Service.Installation;

/// <summary>
/// Active SeTakeOwnershipPrivilege pour reprendre un dossier dont le propriétaire est LocalSystem.
/// </summary>
internal static class PrivilegePrisePossession
{
    private const string NomPrivilege = "SeTakeOwnershipPrivilege";

    public static bool Activer()
    {
        using var processus = new HandleProcessus(PInvoke.GetCurrentProcess());
        SafeFileHandle? jeton = null;
        try
        {
            if (!PInvoke.OpenProcessToken(
                    processus,
                    TOKEN_ACCESS_MASK.TOKEN_ADJUST_PRIVILEGES | TOKEN_ACCESS_MASK.TOKEN_QUERY,
                    out jeton))
            {
                return false;
            }

            unsafe
            {
                if (!PInvoke.LookupPrivilegeValue(null, NomPrivilege, out var luid))
                {
                    return false;
                }

                var privileges = new TOKEN_PRIVILEGES
                {
                    PrivilegeCount = 1,
                };
                privileges.Privileges[0] = new LUID_AND_ATTRIBUTES
                {
                    Luid = luid,
                    Attributes = TOKEN_PRIVILEGES_ATTRIBUTES.SE_PRIVILEGE_ENABLED,
                };

                var handle = new HANDLE(jeton.DangerousGetHandle());
                if (!PInvoke.AdjustTokenPrivileges(handle, false, &privileges, 0, null, null))
                {
                    return false;
                }
            }

            return true;
        }
        finally
        {
            jeton?.Dispose();
        }
    }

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
