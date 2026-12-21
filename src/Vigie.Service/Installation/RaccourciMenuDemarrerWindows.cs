using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.System.Com;

namespace Vigie.Service.Installation;

/// <summary>
/// Raccourci menu Démarrer via IShellLink (jamais de script ni WScript).
/// </summary>
public sealed class RaccourciMenuDemarrerWindows : IRaccourciMenuDemarrer
{
    public static string CheminRaccourci =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
            "Vigie.lnk");

    public void Creer(string cheminCible)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cheminCible);
        var initialiseIci = InitialiserCom();
        try
        {
            var lien = (IShellLinkW)new ShellLinkCoClass();
            lien.SetPath(cheminCible);
            var dossier = Path.GetDirectoryName(cheminCible);
            if (!string.IsNullOrWhiteSpace(dossier))
            {
                lien.SetWorkingDirectory(dossier);
            }

            ((IPersistFile)lien).Save(CheminRaccourci, true);
        }
        finally
        {
            if (initialiseIci)
            {
                PInvoke.CoUninitialize();
            }
        }
    }

    public void Retirer()
    {
        try
        {
            if (File.Exists(CheminRaccourci))
            {
                File.Delete(CheminRaccourci);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static bool InitialiserCom()
    {
        var hr = PInvoke.CoInitializeEx(COINIT.COINIT_APARTMENTTHREADED);
        if (hr.Succeeded)
        {
            return true;
        }

        // RPC_E_CHANGED_MODE : COM déjà initialisé autrement sur ce fil.
        return false;
    }

    [ComImport]
    [Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLinkCoClass
    {
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    private interface IShellLinkW
    {
        void GetPath(IntPtr pszFile, int cch, IntPtr pfd, uint fFlags);

        void GetIDList(out IntPtr ppidl);

        void SetIDList(IntPtr pidl);

        void GetDescription(IntPtr pszName, int cch);

        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);

        void GetWorkingDirectory(IntPtr pszDir, int cch);

        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);

        void GetArguments(IntPtr pszArgs, int cch);

        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);

        void GetHotkey(out short pwHotkey);

        void SetHotkey(short wHotkey);

        void GetShowCmd(out int piShowCmd);

        void SetShowCmd(int iShowCmd);

        void GetIconLocation(IntPtr pszIconPath, int cch, out int piIcon);

        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);

        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);

        void Resolve(IntPtr hwnd, uint fFlags);

        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("0000010b-0000-0000-C000-000000000046")]
    private interface IPersistFile
    {
        void GetClassID(out Guid pClassID);

        [PreserveSig]
        int IsDirty();

        void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);

        void Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, [MarshalAs(UnmanagedType.Bool)] bool fRemember);

        void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);

        void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
    }
}
