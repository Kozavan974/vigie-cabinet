using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using Vigie.Core.Faits;
using Vigie.Service.Reseau;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Diagnostics.ToolHelp;

namespace Vigie.Service.Faits;

/// <summary>
/// Programme, processus et inscriptions Run / dossiers Démarrage.
/// HKCU n’est jamais lu. RunOnce n’est pas un démarrage permanent.
/// </summary>
public sealed class ModuleSauvegardeAutonomeWindows : IModuleSauvegardeAutonome
{
    internal static readonly string[] CheminsRunPermanent =
    [
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run",
        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run",
    ];

    private readonly ILecteurSessionInteractive _sessions;

    public ModuleSauvegardeAutonomeWindows(ILecteurSessionInteractive sessions)
    {
        _sessions = sessions;
    }

    public bool ProgrammePresent
    {
        get
        {
            try
            {
                return File.Exists(CheminsFaits.ExeModule);
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    public bool ProcessusEnCours => ProcessusPresent(CheminsFaits.NomExeModule);

    public bool InscritDemarrage => EstInscritRun() || EstDansDemarrage();

    public bool SessionInteractiveOuverte => _sessions.Lire().Ouverte;

    internal static bool ProcessusPresent(string nomExe)
    {
        HANDLE snapshot = default;
        try
        {
            snapshot = PInvoke.CreateToolhelp32Snapshot(CREATE_TOOLHELP_SNAPSHOT_FLAGS.TH32CS_SNAPPROCESS, 0);
            if (snapshot.IsNull)
            {
                return false;
            }

            var entree = new PROCESSENTRY32W { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32W>() };
            using var safe = HandleVersSafe(snapshot);
            if (!PInvoke.Process32FirstW(safe, ref entree))
            {
                return false;
            }

            do
            {
                var nom = entree.szExeFile.ToString();
                if (string.Equals(nom, nomExe, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            while (PInvoke.Process32NextW(safe, ref entree));

            return false;
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            if (!snapshot.IsNull)
            {
                PInvoke.CloseHandle(snapshot);
            }
        }
    }

    private static SafeFileHandle HandleVersSafe(HANDLE handle)
    {
        unsafe
        {
            return new SafeFileHandle((IntPtr)handle.Value, ownsHandle: false);
        }
    }

    private static bool EstInscritRun()
    {
        foreach (var chemin in CheminsRunPermanent)
        {
            if (CleRunContient(Registry.LocalMachine, chemin))
            {
                return true;
            }
        }

        try
        {
            foreach (var sid in Registry.Users.GetSubKeyNames())
            {
                if (!SidUtilisateurCharge(sid))
                {
                    continue;
                }

                if (CleRunContient(Registry.Users, sid + @"\SOFTWARE\Microsoft\Windows\CurrentVersion\Run")
                    || CleRunContient(Registry.Users, sid + @"\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run"))
                {
                    return true;
                }
            }
        }
        catch (Exception)
        {
        }

        return false;
    }

    internal static bool SidUtilisateurCharge(string sid)
    {
        if (string.IsNullOrWhiteSpace(sid))
        {
            return false;
        }

        if (sid.Equals(".DEFAULT", StringComparison.OrdinalIgnoreCase)
            || sid.Equals("S-1-5-18", StringComparison.OrdinalIgnoreCase)
            || sid.Equals("S-1-5-19", StringComparison.OrdinalIgnoreCase)
            || sid.Equals("S-1-5-20", StringComparison.OrdinalIgnoreCase)
            || sid.EndsWith("_Classes", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return sid.StartsWith("S-1-5-21-", StringComparison.OrdinalIgnoreCase);
    }

    private static bool CleRunContient(RegistryKey racine, string chemin)
    {
        try
        {
            using var cle = racine.OpenSubKey(chemin, writable: false);
            if (cle is null)
            {
                return false;
            }

            foreach (var nom in cle.GetValueNames())
            {
                if (cle.GetValue(nom) is string commande && CommandeLanceModule(commande))
                {
                    return true;
                }
            }
        }
        catch (Exception)
        {
        }

        return false;
    }

    internal static bool CommandeLanceModule(string commande)
    {
        if (string.IsNullOrWhiteSpace(commande))
        {
            return false;
        }

        var texte = commande.Trim();
        string fichier;
        if (texte.StartsWith('"'))
        {
            var fin = texte.IndexOf('"', 1);
            fichier = fin > 1 ? texte[1..fin] : texte.Trim('"');
        }
        else
        {
            var espace = texte.IndexOf(' ');
            fichier = espace < 0 ? texte : texte[..espace];
        }

        var nom = Path.GetFileName(fichier.Trim().Trim('"'));
        return string.Equals(nom, CheminsFaits.NomExeModule, StringComparison.OrdinalIgnoreCase);
    }

    private static bool EstDansDemarrage()
    {
        try
        {
            var commun = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup);
            if (DossierDemarrageContient(commun))
            {
                return true;
            }

            foreach (var sid in Registry.Users.GetSubKeyNames())
            {
                if (!SidUtilisateurCharge(sid))
                {
                    continue;
                }

                using var profil = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\" + sid,
                    writable: false);
                var image = profil?.GetValue("ProfileImagePath") as string;
                if (string.IsNullOrWhiteSpace(image))
                {
                    continue;
                }

                var demarrage = Path.Combine(
                    image,
                    @"AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup");
                if (DossierDemarrageContient(demarrage))
                {
                    return true;
                }
            }
        }
        catch (Exception)
        {
        }

        return false;
    }

    private static bool DossierDemarrageContient(string dossier)
    {
        if (string.IsNullOrWhiteSpace(dossier) || !Directory.Exists(dossier))
        {
            return false;
        }

        foreach (var fichier in Directory.EnumerateFiles(dossier))
        {
            var nom = Path.GetFileName(fichier);
            if (string.Equals(nom, CheminsFaits.NomExeModule, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (nom.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)
                && nom.Contains("Sauvegarde autonome AlmaPro MySQL", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
