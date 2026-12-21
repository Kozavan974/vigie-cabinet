using System.Security.AccessControl;
using System.Security.Principal;

namespace Vigie.Service.Installation;

/// <summary>
/// ACL explicites, non héritées, via les API de sécurité de fichiers .NET.
/// </summary>
public sealed class GestionnaireAclWindows : IGestionnaireAcl
{
    private static readonly SecurityIdentifier Systeme = new(WellKnownSidType.LocalSystemSid, null);
    private static readonly SecurityIdentifier Administrateurs = new(WellKnownSidType.BuiltinAdministratorsSid, null);
    private static readonly SecurityIdentifier Utilisateurs = new(WellKnownSidType.BuiltinUsersSid, null);

    public void AppliquerProgramme(string dossier) =>
        Appliquer(dossier, [
            Ace(Administrateurs, FileSystemRights.FullControl),
            Ace(Systeme, FileSystemRights.FullControl),
            Ace(Utilisateurs, FileSystemRights.ReadAndExecute),
        ]);

    public void AppliquerDonnees(string dossier) =>
        Appliquer(dossier, [
            Ace(Systeme, FileSystemRights.FullControl),
            Ace(Administrateurs, FileSystemRights.FullControl),
        ]);

    public void AppliquerSecrets(string dossier) =>
        Appliquer(dossier, [
            Ace(Systeme, FileSystemRights.FullControl),
        ]);

    public void AppliquerMisDeCote(string dossier) =>
        Appliquer(dossier, [
            Ace(Administrateurs, FileSystemRights.FullControl),
            Ace(Systeme, FileSystemRights.FullControl),
        ]);

    public bool ProgrammeConforme(string dossier) =>
        AucunDroitEcritureHorsAdmins(dossier) && !Herite(dossier);

    public bool DonneesConformes(string dossier) =>
        Seulement(dossier, Systeme, Administrateurs) && !Herite(dossier);

    public bool SecretsConformes(string dossier) =>
        Seulement(dossier, Systeme) && !Herite(dossier);

    private static FileSystemAccessRule Ace(SecurityIdentifier sid, FileSystemRights droits) =>
        new(
            sid,
            droits,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
            PropagationFlags.None,
            AccessControlType.Allow);

    private static void Appliquer(string dossier, FileSystemAccessRule[] regles)
    {
        Directory.CreateDirectory(dossier);
        var info = new DirectoryInfo(dossier);
        var securite = new DirectorySecurity();
        securite.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        foreach (var ace in securite.GetAccessRules(true, true, typeof(SecurityIdentifier))
                     .Cast<FileSystemAccessRule>()
                     .ToArray())
        {
            securite.RemoveAccessRule(ace);
        }

        foreach (var regle in regles)
        {
            securite.AddAccessRule(regle);
        }

        info.SetAccessControl(securite);
    }

    private static bool Herite(string dossier)
    {
        if (!Directory.Exists(dossier))
        {
            return true;
        }

        var securite = new DirectoryInfo(dossier).GetAccessControl();
        return !securite.AreAccessRulesProtected;
    }

    private static bool Seulement(string dossier, params SecurityIdentifier[] autorises)
    {
        if (!Directory.Exists(dossier))
        {
            return false;
        }

        var securite = new DirectoryInfo(dossier).GetAccessControl();
        foreach (FileSystemAccessRule ace in securite.GetAccessRules(true, false, typeof(SecurityIdentifier)))
        {
            if (ace.IdentityReference is not SecurityIdentifier sid)
            {
                return false;
            }

            if (ace.AccessControlType == AccessControlType.Allow && !autorises.Any(a => a.Equals(sid)))
            {
                return false;
            }
        }

        return true;
    }

    private static bool AucunDroitEcritureHorsAdmins(string dossier)
    {
        if (!Directory.Exists(dossier))
        {
            return false;
        }

        const FileSystemRights ecriture =
            FileSystemRights.WriteData
            | FileSystemRights.AppendData
            | FileSystemRights.WriteExtendedAttributes
            | FileSystemRights.WriteAttributes
            | FileSystemRights.Delete
            | FileSystemRights.DeleteSubdirectoriesAndFiles
            | FileSystemRights.ChangePermissions
            | FileSystemRights.TakeOwnership;

        var securite = new DirectoryInfo(dossier).GetAccessControl();
        foreach (FileSystemAccessRule ace in securite.GetAccessRules(true, false, typeof(SecurityIdentifier)))
        {
            if (ace.AccessControlType != AccessControlType.Allow)
            {
                continue;
            }

            if (ace.IdentityReference is not SecurityIdentifier sid)
            {
                return false;
            }

            if ((ace.FileSystemRights & ecriture) == 0)
            {
                continue;
            }

            if (!sid.Equals(Administrateurs) && !sid.Equals(Systeme))
            {
                return false;
            }
        }

        return true;
    }
}
