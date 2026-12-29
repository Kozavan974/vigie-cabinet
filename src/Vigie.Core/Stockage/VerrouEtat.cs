using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace Vigie.Core.Stockage;

/// <summary>
/// Verrou inter-processus autour de etat.json (service SYSTEM et installateur administrateur).
/// </summary>
internal sealed class VerrouEtat : IDisposable
{
    private static readonly TimeSpan DelaiAttente = TimeSpan.FromSeconds(10);
    private readonly Mutex _mutex;
    private bool _possede;
    private bool _dispose;

    private VerrouEtat(Mutex mutex)
    {
        _mutex = mutex;
        _possede = true;
    }

    public static VerrouEtat? Prendre(string racine, JournalTechnique journal)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(racine);
        ArgumentNullException.ThrowIfNull(journal);

        Mutex? mutex = null;
        try
        {
            mutex = OuvrirOuCreer(Nom(racine));
            try
            {
                if (!mutex.WaitOne(DelaiAttente))
                {
                    journal.Noter("Verrou d'etat occupe.");
                    mutex.Dispose();
                    return null;
                }
            }
            catch (AbandonedMutexException)
            {
                // Le processus précédent s'est arrêté en tenant le verrou : on le reprend.
            }

            return new VerrouEtat(mutex);
        }
        catch (Exception ex)
        {
            mutex?.Dispose();
            journal.Noter("Verrou d'etat inaccessible ; " + ex.GetType().Name + ".");
            return null;
        }
    }

    public void Dispose()
    {
        if (_dispose)
        {
            return;
        }

        _dispose = true;
        if (_possede)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (Exception)
            {
            }

            _possede = false;
        }

        _mutex.Dispose();
    }

    internal static string Nom(string racine)
    {
        var normalise = Path.GetFullPath(racine).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .ToUpperInvariant();
        var empreinte = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalise)));
        return @"Global\Vigie.Etat." + empreinte[..16];
    }

    [SupportedOSPlatform("windows")]
    private static Mutex OuvrirOuCreer(string nom)
    {
        try
        {
            return MutexAcl.Create(initiallyOwned: false, nom, out _, CreerSecurite());
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            // Un mutex déjà nommé ne peut pas être recréé avec une ACL : on l'ouvre s'il existe.
            if (MutexAcl.TryOpenExisting(nom, MutexRights.Modify | MutexRights.Synchronize, out var existant)
                && existant is not null)
            {
                return existant;
            }

            throw;
        }
    }

    [SupportedOSPlatform("windows")]
    internal static MutexSecurity CreerSecurite()
    {
        var securite = new MutexSecurity();
        var droits = MutexRights.FullControl;
        securite.AddAccessRule(new MutexAccessRule(
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            droits,
            AccessControlType.Allow));
        securite.AddAccessRule(new MutexAccessRule(
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
            droits,
            AccessControlType.Allow));

        // Jeton filtré (admin non élevé) : le SID Administrateurs est en refus seul.
        // Le SID de l'utilisateur courant permet au processus créateur de rouvrir le mutex.
        var utilisateur = WindowsIdentity.GetCurrent().User;
        if (utilisateur is not null)
        {
            securite.AddAccessRule(new MutexAccessRule(utilisateur, droits, AccessControlType.Allow));
        }

        return securite;
    }
}
