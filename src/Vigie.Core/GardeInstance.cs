using System.Collections.Concurrent;
using System.Threading;

namespace Vigie.Core;

/// <summary>
/// Instance unique d’un programme de session (icône ou fenêtre).
/// </summary>
public enum IssueGardeInstance
{
    Acquise,
    DejaPresente,
    AccesRefuse,
}

/// <summary>
/// Mutex nommé de session, avec reprise après un arrêt brutal.
/// </summary>
public sealed class GardeInstance : IDisposable
{
    public const string NomTray = @"Local\Vigie.Tray.InstanceUnique";

    public const string NomFenetre = @"Local\Vigie.App.InstanceUnique";

    public const string NomSignalFenetre = @"Local\Vigie.App.RamenerFenetre";

    private static readonly ConcurrentDictionary<string, byte> NomsPossedes = new(StringComparer.Ordinal);

    private readonly Mutex? _mutex;
    private readonly string _nom;
    private bool _possede;
    private bool _dispose;

    private GardeInstance(Mutex? mutex, string nom, bool possede)
    {
        _mutex = mutex;
        _nom = nom;
        _possede = possede;
    }

    public bool Acquise => _possede && _mutex is not null;

    public static IssueGardeInstance Essayer(string nom, out GardeInstance? garde)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nom);
        garde = null;
        if (!NomsPossedes.TryAdd(nom, 0))
        {
            return IssueGardeInstance.DejaPresente;
        }

        Mutex? mutex = null;
        var acquis = false;
        try
        {
            mutex = new Mutex(initiallyOwned: false, nom, out _);
            var possede = false;
            try
            {
                possede = mutex.WaitOne(TimeSpan.Zero);
            }
            catch (AbandonedMutexException)
            {
                // Le processus précédent s’est arrêté sans libérer le mutex.
                possede = true;
            }

            if (!possede)
            {
                mutex.Dispose();
                return IssueGardeInstance.DejaPresente;
            }

            garde = new GardeInstance(mutex, nom, possede: true);
            acquis = true;
            return IssueGardeInstance.Acquise;
        }
        catch (UnauthorizedAccessException)
        {
            mutex?.Dispose();
            return IssueGardeInstance.AccesRefuse;
        }
        catch (AbandonedMutexException)
        {
            if (mutex is null)
            {
                try
                {
                    mutex = new Mutex(initiallyOwned: false, nom, out _);
                    mutex.WaitOne(TimeSpan.Zero);
                }
                catch (AbandonedMutexException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                    mutex?.Dispose();
                    return IssueGardeInstance.AccesRefuse;
                }
            }

            if (mutex is null)
            {
                return IssueGardeInstance.AccesRefuse;
            }

            garde = new GardeInstance(mutex, nom, possede: true);
            acquis = true;
            return IssueGardeInstance.Acquise;
        }
        finally
        {
            if (!acquis)
            {
                NomsPossedes.TryRemove(nom, out _);
            }
        }
    }

    public static EventWaitHandle? CreerSignal(string nom)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nom);
        try
        {
            return new EventWaitHandle(false, EventResetMode.AutoReset, nom);
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static bool Signaler(string nom)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nom);
        try
        {
            using var signal = EventWaitHandle.OpenExisting(nom);
            return signal.Set();
        }
        catch (WaitHandleCannotBeOpenedException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (_dispose)
        {
            return;
        }

        _dispose = true;
        if (_mutex is null)
        {
            return;
        }

        if (_possede)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
            }

            _possede = false;
        }

        _mutex.Dispose();
        NomsPossedes.TryRemove(_nom, out _);
    }
}
