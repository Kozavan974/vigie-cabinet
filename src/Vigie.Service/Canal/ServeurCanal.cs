using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Vigie.Core.Budget;
using Vigie.Core.Canal;
using Vigie.Core.Stockage;
using Vigie.Service.Reseau;
using Windows.Win32;
using Windows.Win32.Security;
using Windows.Win32.Storage.FileSystem;
using Windows.Win32.System.Pipes;
using Windows.Win32.System.Threading;

namespace Vigie.Service.Canal;

/// <summary>
/// Serveur du canal nommé local. Mode message, ACL explicite, identité, rejets.
/// </summary>
public sealed class ServeurCanal : IDisposable
{
    private const string SddlCanal = "D:P(D;;GA;;;NU)(A;;GA;;;SY)(A;;GRGW;;;IU)";
    private const uint InstancesMax = 16;
    private const uint TamponTuyau = 128 * 1024;
    private const uint RejetClientsDistants = 0x00000008;
    private const int ErreurTuyauDejaConnecte = 535;
    private const int ErreurDonneesRestantes = 234;

    private readonly OptionsCanal _options;
    private readonly Func<EtatPoste?> _lireEtat;
    private readonly Func<ISourcePresenceLocale?> _lirePresence;
    private readonly Func<ReleveBudget?> _lireBudget;
    private readonly Action<string> _noter;
    private readonly TimeProvider _horloge;
    private readonly IVerificateurIdentite _identite;
    private readonly ISondeElevation _elevation;
    private readonly CompteurRejets _rejets;
    private readonly CancellationTokenSource _arret = new();
    private readonly object _verrou = new();
    private Thread? _ecoute;
    private uint _idFilEcoute;
    private SafeFileHandle? _tuyauEcoute;
    private bool _dispose;

    public ServeurCanal(
        OptionsCanal options,
        Func<EtatPoste?> lireEtat,
        Action<string> noter,
        TimeProvider horloge,
        Func<ISourcePresenceLocale?>? lirePresence = null,
        Func<ReleveBudget?>? lireBudget = null)
    {
        _options = options;
        _lireEtat = lireEtat;
        _lirePresence = lirePresence ?? (() => null);
        _lireBudget = lireBudget ?? (() => null);
        _noter = noter;
        _horloge = horloge;
        _identite = options.Identite ?? new IdentiteWindows(options.DossierInstallation);
        _elevation = options.Elevation ?? new SondeElevationWindows();
        _rejets = new CompteurRejets(horloge);
    }

    public void Demarrer()
    {
        ObjectDisposedException.ThrowIf(_dispose, this);
        if (_ecoute is not null)
        {
            return;
        }

        _ecoute = new Thread(BoucleEcoute)
        {
            IsBackground = true,
            Name = "Vigie.Canal",
        };
        _ecoute.Start();
    }

    public void Dispose()
    {
        if (_dispose)
        {
            return;
        }

        _dispose = true;
        _arret.Cancel();
        var limite = Environment.TickCount64 + 2000;
        while (_ecoute is not null && Environment.TickCount64 < limite)
        {
            AnnulerIoFilEcoute();
            if (_ecoute.Join(50))
            {
                break;
            }
        }

        _arret.Dispose();
    }

    private void BoucleEcoute()
    {
        _idFilEcoute = PInvoke.GetCurrentThreadId();
        while (!_arret.IsCancellationRequested)
        {
            SafeFileHandle? tuyau = null;
            try
            {
                tuyau = CreerInstance();
                if (tuyau is null || tuyau.IsInvalid)
                {
                    _noter("Canal : creation impossible (" + Marshal.GetLastWin32Error() + ").");
                    tuyau?.Dispose();
                    Thread.Sleep(500);
                    continue;
                }

                lock (_verrou)
                {
                    _tuyauEcoute = tuyau;
                }

                bool connecte;
                unsafe
                {
                    connecte = PInvoke.ConnectNamedPipe(HandleDe(tuyau), null);
                }

                if (!connecte && Marshal.GetLastWin32Error() != ErreurTuyauDejaConnecte)
                {
                    OublierEcoute(tuyau);
                    tuyau.Dispose();
                    if (_arret.IsCancellationRequested)
                    {
                        return;
                    }

                    Thread.Sleep(500);
                    continue;
                }

                if (_arret.IsCancellationRequested)
                {
                    OublierEcoute(tuyau);
                    tuyau.Dispose();
                    return;
                }

                OublierEcoute(tuyau);

                var handle = tuyau;
                // Servir lit et écrit de façon synchrone : un fil dédié évite
                // qu'une connexion déjà acceptée attende un pool occupé.
                var fil = new Thread(() => Servir(handle))
                {
                    IsBackground = true,
                    Name = "Vigie.Canal.Servir",
                };
                fil.Start();
            }
            catch (Exception)
            {
                tuyau?.Dispose();
                if (_arret.IsCancellationRequested)
                {
                    return;
                }

                Thread.Sleep(500);
            }
        }
    }

    private unsafe SafeFileHandle CreerInstance()
    {
        void* descripteur = null;
        try
        {
            if (!PInvoke.ConvertStringSecurityDescriptorToSecurityDescriptor(
                    SddlCanal,
                    PInvoke.SDDL_REVISION_1,
                    out var descripteurSecurite,
                    out _))
            {
                _noter("Canal : ACL impossible (" + Marshal.GetLastWin32Error() + ").");
                return new SafeFileHandle(nint.Zero, ownsHandle: false);
            }

            descripteur = descripteurSecurite.Value;
            var attributs = new SECURITY_ATTRIBUTES
            {
                nLength = (uint)sizeof(SECURITY_ATTRIBUTES),
                lpSecurityDescriptor = descripteur,
                bInheritHandle = false,
            };

            var nom = @"\\.\pipe\" + _options.NomCanal;
            var acces = FILE_FLAGS_AND_ATTRIBUTES.PIPE_ACCESS_DUPLEX;
            var mode = NAMED_PIPE_MODE.PIPE_TYPE_MESSAGE
                | NAMED_PIPE_MODE.PIPE_READMODE_MESSAGE
                | NAMED_PIPE_MODE.PIPE_WAIT
                | (NAMED_PIPE_MODE)RejetClientsDistants;

            var tuyau = PInvoke.CreateNamedPipe(
                nom,
                acces,
                mode,
                InstancesMax,
                TamponTuyau,
                TamponTuyau,
                0,
                attributs);
            if (tuyau.IsInvalid)
            {
                _noter("Canal : CreateNamedPipe impossible (" + Marshal.GetLastWin32Error() + ").");
            }

            return tuyau;
        }
        finally
        {
            if (descripteur is not null)
            {
                PInvoke.LocalFree(new Windows.Win32.Foundation.HLOCAL(descripteur));
            }
        }
    }

    private void Servir(SafeFileHandle tuyau)
    {
        try
        {
            if (!PInvoke.GetNamedPipeClientProcessId(tuyau, out var processus))
            {
                return;
            }

            if (_rejets.EstRefuse(processus))
            {
                return;
            }

            var identite = _identite.Lire(tuyau.DangerousGetHandle());
            if (identite is null || !identite.ProgrammeReconnu)
            {
                return;
            }

            var sessionConnexion = identite.Session;
            var tampon = new byte[LimitesCanal.TailleMaxMessage + 1];

            while (!_arret.IsCancellationRequested)
            {
                if (!LireMessage(tuyau, tampon, out var longueur, out var tropLong))
                {
                    return;
                }

                if (tropLong)
                {
                    if (CompterRejet(processus))
                    {
                        return;
                    }

                    continue;
                }

                var issue = LecteurEnveloppe.Lire(tampon.AsSpan(0, longueur), out var demande);
                if (issue != IssueLectureCanal.Ok || demande is null || !TypesCanal.EstDemandeJ13(demande.Type) || !TraitementDemandes.SchemaValide(demande))
                {
                    if (CompterRejet(processus))
                    {
                        return;
                    }

                    continue;
                }

                var identiteCourante = _identite.Lire(tuyau.DangerousGetHandle()) ?? identite;
                var reponse = TraitementDemandes.Repondre(
                    demande,
                    identiteCourante,
                    sessionConnexion,
                    _elevation,
                    tuyau.DangerousGetHandle(),
                    _lireEtat(),
                    _lirePresence(),
                    _horloge,
                    _lireBudget());
                if (!EcrireMessage(tuyau, LecteurEnveloppe.Ecrire(reponse)))
                {
                    return;
                }
            }
        }
        finally
        {
            PInvoke.DisconnectNamedPipe(tuyau);
            tuyau.Dispose();
        }
    }

    private bool CompterRejet(uint processus)
    {
        if (!_rejets.NoterRejet(processus))
        {
            return false;
        }

        _noter("Canal : 10 rejets, connexion fermee.");
        return true;
    }

    private static unsafe bool LireMessage(SafeFileHandle tuyau, byte[] tampon, out int longueur, out bool tropLong)
    {
        longueur = 0;
        tropLong = false;
        uint lus = 0;
        fixed (byte* p = tampon)
        {
            var ok = PInvoke.ReadFile(HandleDe(tuyau), p, (uint)tampon.Length, &lus, null);
            if (!ok)
            {
                if (Marshal.GetLastWin32Error() == ErreurDonneesRestantes)
                {
                    tropLong = true;
                    Drain(tuyau);
                    return true;
                }

                return false;
            }
        }

        longueur = (int)lus;
        if (longueur > LimitesCanal.TailleMaxMessage)
        {
            tropLong = true;
        }

        return true;
    }

    private static unsafe void Drain(SafeFileHandle tuyau)
    {
        var poubelle = new byte[4096];
        uint lus = 0;
        fixed (byte* p = poubelle)
        {
            while (true)
            {
                var ok = PInvoke.ReadFile(HandleDe(tuyau), p, (uint)poubelle.Length, &lus, null);
                if (ok)
                {
                    return;
                }

                if (Marshal.GetLastWin32Error() != ErreurDonneesRestantes)
                {
                    return;
                }
            }
        }
    }

    private static unsafe bool EcrireMessage(SafeFileHandle tuyau, byte[] octets)
    {
        uint ecrits = 0;
        fixed (byte* p = octets)
        {
            return PInvoke.WriteFile(HandleDe(tuyau), p, (uint)octets.Length, &ecrits, null) && ecrits == (uint)octets.Length;
        }
    }

    private static Windows.Win32.Foundation.HANDLE HandleDe(SafeFileHandle tuyau) => new(tuyau.DangerousGetHandle());

    private void OublierEcoute(SafeFileHandle tuyau)
    {
        lock (_verrou)
        {
            if (ReferenceEquals(_tuyauEcoute, tuyau))
            {
                _tuyauEcoute = null;
            }
        }
    }

    private void AnnulerIoFilEcoute()
    {
        var id = _idFilEcoute;
        if (id == 0)
        {
            return;
        }

        var fil = PInvoke.OpenThread(THREAD_ACCESS_RIGHTS.THREAD_TERMINATE, false, id);
        if (fil.IsNull)
        {
            return;
        }

        try
        {
            PInvoke.CancelSynchronousIo(fil);
        }
        finally
        {
            PInvoke.CloseHandle(fil);
        }
    }
}
