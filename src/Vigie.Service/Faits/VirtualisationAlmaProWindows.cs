using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Vigie.Core.Faits;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security;
using Windows.Win32.System.Diagnostics.ToolHelp;
using Windows.Win32.System.Threading;

namespace Vigie.Service.Faits;

/// <summary>
/// Virtualisation du processus AlmaPro, lecture seule.
/// </summary>
public sealed class VirtualisationAlmaProWindows : ISondeVirtualisationAlmaPro
{
    public LectureVirtualisation Lire()
    {
        HANDLE snapshot = default;
        try
        {
            snapshot = PInvoke.CreateToolhelp32Snapshot(CREATE_TOOLHELP_SNAPSHOT_FLAGS.TH32CS_SNAPPROCESS, 0);
            if (snapshot.IsNull)
            {
                return new LectureVirtualisation();
            }

            var entree = new PROCESSENTRY32W { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32W>() };
            using var safe = HandleVersSafe(snapshot);
            if (!PInvoke.Process32FirstW(safe, ref entree))
            {
                return new LectureVirtualisation();
            }

            do
            {
                var nom = entree.szExeFile.ToString();
                if (!string.Equals(nom, "AlmaProV4.exe", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return LireProcessus(entree.th32ProcessID);
            }
            while (PInvoke.Process32NextW(safe, ref entree));
        }
        catch (Exception)
        {
        }
        finally
        {
            if (!snapshot.IsNull)
            {
                PInvoke.CloseHandle(snapshot);
            }
        }

        return new LectureVirtualisation();
    }

    private static LectureVirtualisation LireProcessus(uint pid)
    {
        HANDLE processus = default;
        SafeFileHandle? jeton = null;
        try
        {
            processus = PInvoke.OpenProcess(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (processus.IsNull)
            {
                return new LectureVirtualisation { ProcessusTrouve = true };
            }

            using var processusSafe = HandleVersSafe(processus);
            if (!PInvoke.OpenProcessToken(processusSafe, TOKEN_ACCESS_MASK.TOKEN_QUERY, out jeton)
                || jeton is null
                || jeton.IsInvalid)
            {
                return new LectureVirtualisation { ProcessusTrouve = true };
            }

            return new LectureVirtualisation
            {
                ProcessusTrouve = true,
                Autorisee = LireDword(jeton, TOKEN_INFORMATION_CLASS.TokenVirtualizationAllowed),
                Active = LireDword(jeton, TOKEN_INFORMATION_CLASS.TokenVirtualizationEnabled),
            };
        }
        catch (Exception)
        {
            return new LectureVirtualisation { ProcessusTrouve = true };
        }
        finally
        {
            jeton?.Dispose();

            if (!processus.IsNull)
            {
                PInvoke.CloseHandle(processus);
            }
        }
    }

    private static unsafe bool LireDword(SafeFileHandle jeton, TOKEN_INFORMATION_CLASS classe)
    {
        uint valeur = 0;
        uint besoin = 0;
        if (!PInvoke.GetTokenInformation(jeton, classe, &valeur, sizeof(uint), out besoin))
        {
            return false;
        }

        return valeur != 0;
    }

    private static SafeFileHandle HandleVersSafe(HANDLE handle)
    {
        unsafe
        {
            return new SafeFileHandle((IntPtr)handle.Value, ownsHandle: false);
        }
    }
}
