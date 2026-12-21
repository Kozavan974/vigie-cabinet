using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Threading;

namespace Vigie.Service.Canal;

/// <summary>
/// Identité de l’appelant : processus, session, chemin exact, signature.
/// </summary>
public sealed class IdentiteWindows : IVerificateurIdentite
{
    private readonly string _dossierInstallation;
    private readonly string _cheminService;

    public IdentiteWindows(string dossierInstallation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dossierInstallation);
        _dossierInstallation = Path.GetFullPath(dossierInstallation)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        _cheminService = Environment.ProcessPath ?? Path.Combine(_dossierInstallation, "Vigie.Service.exe");
    }

    public IdentiteAppelant? Lire(nint handleCanal)
    {
        var tuyau = new HANDLE(handleCanal);
        uint processus = 0;
        unsafe
        {
            if (!PInvoke.GetNamedPipeClientProcessId(tuyau, &processus) || processus == 0)
            {
                return null;
            }
        }

        uint session = 0;
        unsafe
        {
            if (!PInvoke.ProcessIdToSessionId(processus, &session))
            {
                return null;
            }
        }

        var chemin = LireChemin(processus);
        if (chemin is null)
        {
            return new IdentiteAppelant
            {
                Chemin = "",
                Session = session,
                Processus = processus,
                ProgrammeReconnu = false,
                EstIcone = false,
            };
        }

        var nom = Path.GetFileName(chemin);
        var dossier = Path.GetDirectoryName(Path.GetFullPath(chemin))
            ?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var nomOk = nom is "Vigie.Tray.exe" or "Vigie.App.exe";
        var dossierOk = dossier is not null
            && string.Equals(dossier, _dossierInstallation, StringComparison.OrdinalIgnoreCase);
        var signatureOk = nomOk && dossierOk && SignatureAuthenticode.AccepteAppelant(_cheminService, chemin);

        return new IdentiteAppelant
        {
            Chemin = chemin,
            Session = session,
            Processus = processus,
            ProgrammeReconnu = nomOk && dossierOk && signatureOk,
            EstIcone = nomOk && dossierOk && signatureOk && nom == "Vigie.Tray.exe",
        };
    }

    private static string? LireChemin(uint processus)
    {
        HANDLE handle = default;
        try
        {
            handle = PInvoke.OpenProcess(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, processus);
            if (handle.IsNull)
            {
                return null;
            }

            Span<char> tampon = stackalloc char[1024];
            uint taille = (uint)tampon.Length;
            unsafe
            {
                fixed (char* p = tampon)
                {
                    if (!PInvoke.QueryFullProcessImageName(handle, PROCESS_NAME_FORMAT.PROCESS_NAME_WIN32, p, &taille))
                    {
                        return null;
                    }
                }
            }

            return new string(tampon[..(int)taille]);
        }
        finally
        {
            if (!handle.IsNull)
            {
                PInvoke.CloseHandle(handle);
            }
        }
    }
}
