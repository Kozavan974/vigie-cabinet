using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;
using Vigie.Core;
using Vigie.Core.Budget;
using Vigie.Core.Canal;
using Vigie.Core.Stockage;
using Vigie.Service.Calme;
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
    private readonly ConcurrentDictionary<int, ConnexionIcone> _icones = new();
    private Thread? _ecoute;
    private uint _idFilEcoute;
    private SafeFileHandle? _tuyauEcoute;
    private int _prochaineConnexion;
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
            ConnexionIcone? icone = null;
            var idConnexion = 0;
            if (identite.EstIcone)
            {
                idConnexion = Interlocked.Increment(ref _prochaineConnexion);
                icone = new ConnexionIcone(tuyau, sessionConnexion);
                _icones[idConnexion] = icone;
            }

            try
            {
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
                    if (issue != IssueLectureCanal.Ok || demande is null)
                    {
                        if (CompterRejet(processus))
                        {
                            return;
                        }

                        continue;
                    }

                    if (icone is not null &&
                        demande.ReponseA is { } reponseA &&
                        (TypesCanal.EstReponseSessionInactivite(demande.Type)
                            || TypesCanal.EstReponseSessionControle(demande.Type)) &&
                        icone.Attentes.TryRemove(reponseA, out var attente))
                    {
                        attente.TrySetResult(demande);
                        continue;
                    }

                    if (!TypesCanal.EstDemandeJ13(demande.Type) || !TraitementDemandes.SchemaValide(demande))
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
                    if (!EcrireVers(tuyau, icone, LecteurEnveloppe.Ecrire(reponse)))
                    {
                        return;
                    }
                }
            }
            finally
            {
                if (idConnexion != 0)
                {
                    _icones.TryRemove(idConnexion, out _);
                }

                icone?.AbandonnerAttentes();
            }
        }
        finally
        {
            PInvoke.DisconnectNamedPipe(tuyau);
            tuyau.Dispose();
        }
    }

    public (Niveau Niveau, Dictionary<string, object?> Details)? DemanderControleSession(string code)
    {
        if (!TypesCanal.EstCodeSessionControle(code) || code is not ("NET-08" or "NET-09"))
        {
            return null;
        }

        var icones = _icones.Values.ToArray();
        if (icones.Length == 0)
        {
            return null;
        }

        foreach (var icone in icones)
        {
            var sessionCible = icone.Session;
            var lu = EssayerControleIcone(icone, code, sessionCible);
            if (lu is not null)
            {
                return lu;
            }
        }

        return null;
    }

    public MesureInactivite LireInactiviteSessions(bool sessionOuverte)
    {
        if (!sessionOuverte)
        {
            return MesureInactivite.AucuneSession;
        }

        var icones = _icones.Values.ToArray();
        if (icones.Length == 0)
        {
            return MesureInactivite.SansReponse;
        }

        var inactifs = new List<int>();
        var pleinEcran = false;
        foreach (var icone in icones)
        {
            if (!EssayerLireIcone(icone, out var secondes, out var plein))
            {
                return MesureInactivite.SansReponse;
            }

            inactifs.Add(secondes);
            pleinEcran |= plein;
        }

        return new MesureInactivite(true, true, inactifs, pleinEcran);
    }

    private (Niveau Niveau, Dictionary<string, object?> Details)? EssayerControleIcone(
        ConnexionIcone icone,
        string code,
        uint sessionCible)
    {
        if (icone.Session != sessionCible)
        {
            return null;
        }

        var demande = EnveloppeCanal.Demande(
            TypesCanal.SessionControle,
            JsonSerializer.SerializeToElement(new Dictionary<string, object?>
            {
                ["code"] = code,
            }));
        var attente = new TaskCompletionSource<EnveloppeCanal>(TaskCreationOptions.RunContinuationsAsynchronously);
        icone.Attentes[demande.Id] = attente;
        try
        {
            if (!EcrireVers(icone.Tuyau, icone, LecteurEnveloppe.Ecrire(demande)))
            {
                return null;
            }

            var delai = code == "NET-08" ? TimeSpan.FromSeconds(8) : TimeSpan.FromSeconds(3);
            if (!attente.Task.Wait(delai))
            {
                return null;
            }

            var reponse = attente.Task.Result;
            if (icone.Session != sessionCible)
            {
                return null;
            }

            if (!reponse.Donnees.TryGetProperty("code", out var codeEl)
                || codeEl.ValueKind != JsonValueKind.String
                || !string.Equals(codeEl.GetString(), code, StringComparison.Ordinal))
            {
                return null;
            }

            if (!reponse.Donnees.TryGetProperty("niveau", out var niveauEl)
                || niveauEl.ValueKind != JsonValueKind.String
                || !NomsSchema.TryNiveau(niveauEl.GetString(), out var niveau))
            {
                return null;
            }

            var details = new Dictionary<string, object?>(StringComparer.Ordinal);
            if (reponse.Donnees.TryGetProperty("details", out var detailsEl)
                && detailsEl.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in detailsEl.EnumerateObject())
                {
                    details[prop.Name] = LireValeurDetail(prop.Value);
                }
            }

            return (niveau, details);
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            icone.Attentes.TryRemove(demande.Id, out _);
        }
    }

    private static object? LireValeurDetail(JsonElement valeur) => valeur.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.String => valeur.GetString(),
        JsonValueKind.Number when valeur.TryGetInt32(out var n) => n,
        JsonValueKind.Null => null,
        _ => null,
    };

    private bool EssayerLireIcone(ConnexionIcone icone, out int secondes, out bool pleinEcran)
    {
        secondes = 0;
        pleinEcran = false;
        var demande = EnveloppeCanal.Demande(
            TypesCanal.SessionInactiviteLire,
            JsonSerializer.SerializeToElement(new Dictionary<string, object?>()));
        var attente = new TaskCompletionSource<EnveloppeCanal>(TaskCreationOptions.RunContinuationsAsynchronously);
        icone.Attentes[demande.Id] = attente;
        try
        {
            if (!EcrireVers(icone.Tuyau, icone, LecteurEnveloppe.Ecrire(demande)))
            {
                return false;
            }

            if (!attente.Task.Wait(TimeSpan.FromSeconds(2)))
            {
                return false;
            }

            var reponse = attente.Task.Result;
            if (!reponse.Donnees.TryGetProperty("inactifDepuisSecondes", out var inactif) ||
                inactif.ValueKind != JsonValueKind.Number ||
                !inactif.TryGetInt32(out secondes) ||
                secondes < 0)
            {
                return false;
            }

            if (reponse.Donnees.TryGetProperty("pleinEcran", out var plein) &&
                plein.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                pleinEcran = plein.GetBoolean();
            }

            return true;
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            icone.Attentes.TryRemove(demande.Id, out _);
        }
    }

    private static bool EcrireVers(SafeFileHandle tuyau, ConnexionIcone? icone, byte[] octets)
    {
        if (icone is null)
        {
            return EcrireMessage(tuyau, octets);
        }

        lock (icone.VerrouEcriture)
        {
            return EcrireMessage(tuyau, octets);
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

    private sealed class ConnexionIcone
    {
        public ConnexionIcone(SafeFileHandle tuyau, uint session)
        {
            Tuyau = tuyau;
            Session = session;
        }

        public SafeFileHandle Tuyau { get; }

        public uint Session { get; }

        public object VerrouEcriture { get; } = new();

        public ConcurrentDictionary<string, TaskCompletionSource<EnveloppeCanal>> Attentes { get; } =
            new(StringComparer.Ordinal);

        public void AbandonnerAttentes()
        {
            foreach (var paire in Attentes)
            {
                if (Attentes.TryRemove(paire.Key, out var attente))
                {
                    attente.TrySetCanceled();
                }
            }
        }
    }
}
