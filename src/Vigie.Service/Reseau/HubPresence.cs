using System.Net.Security;
using System.Text.Json;
using Vigie.Core.Canal;
using Vigie.Core.Protocole;

namespace Vigie.Service.Reseau;

/// <summary>
/// Registre en mémoire des postes et diffusion de <c>cabinet.etat</c>.
/// </summary>
public sealed class HubPresence : ISourcePresenceLocale, IDisposable
{
    private readonly TimeProvider _horloge;
    private readonly string _nomPosteServeur;
    private readonly string _nomWindowsServeur;
    private readonly ILecteurSessionInteractive _sessionInteractive;
    private readonly Func<string?>? _lireFuseauCabinet;
    private readonly object _verrou = new();
    private readonly Dictionary<string, EntreePostePresence> _postes = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<SessionCabinet> _sessions = [];
    private readonly CancellationTokenSource _arret = new();
    private DateTimeOffset _dernierEnvoiEtat = DateTimeOffset.MinValue;
    private bool _changementEnAttente;
    private Task? _boucleDiffusion;
    private bool _dispose;

    public HubPresence(
        TimeProvider horloge,
        string nomPosteServeur,
        string nomWindowsServeur,
        ILecteurSessionInteractive? sessionInteractive = null,
        Func<string?>? lireFuseauCabinet = null)
    {
        _horloge = horloge;
        _nomPosteServeur = string.IsNullOrWhiteSpace(nomPosteServeur) ? Environment.MachineName : nomPosteServeur;
        _nomWindowsServeur = string.IsNullOrWhiteSpace(nomWindowsServeur) ? Environment.MachineName : nomWindowsServeur;
        _sessionInteractive = sessionInteractive ?? new LecteurSessionInteractiveWindows();
        _lireFuseauCabinet = lireFuseauCabinet;
        EnregistrerServeurLocal();
        _boucleDiffusion = Task.Run(() => BoucleDiffusionAsync(_arret.Token));
    }

    public bool ServeurJoignable => true;

    public IReadOnlyList<EntreePostePresence> ListerPostes()
    {
        lock (_verrou)
        {
            RafraichirInjoignablesSansVerrou();
            ActualiserServeurLocalSansVerrou();
            return _postes.Values
                .OrderBy(p => p.NomPoste, StringComparer.OrdinalIgnoreCase)
                .Select(Cloner)
                .ToArray();
        }
    }

    public void EnregistrerSession(SslStream ssl)
    {
        ArgumentNullException.ThrowIfNull(ssl);
        lock (_verrou)
        {
            _sessions.Add(new SessionCabinet(ssl));
        }
    }

    public void RetirerSession(SslStream ssl)
    {
        lock (_verrou)
        {
            _sessions.RemoveAll(s => ReferenceEquals(s.Ssl, ssl));
        }
    }

    public void NoterOuverture(string nomPoste, string nomWindows, string role)
    {
        lock (_verrou)
        {
            var cle = Cle(nomPoste, nomWindows);
            if (!_postes.TryGetValue(cle, out var entree))
            {
                entree = new EntreePostePresence
                {
                    NomPoste = string.IsNullOrWhiteSpace(nomPoste) ? nomWindows : nomPoste,
                    NomWindows = nomWindows,
                    Role = NormaliserRole(role),
                    Etat = EtatsPresence.Allume,
                };
                _postes[cle] = entree;
            }
            else
            {
                entree.NomPoste = string.IsNullOrWhiteSpace(nomPoste) ? entree.NomPoste : nomPoste;
                entree.NomWindows = string.IsNullOrWhiteSpace(nomWindows) ? entree.NomWindows : nomWindows;
                entree.Role = NormaliserRole(role);
            }

            entree.Etat = EtatsPresence.Allume;
            entree.DernierContact = _horloge.GetUtcNow();
            _changementEnAttente = true;
        }
    }

    public void NoterPresence(
        string nomPoste,
        string nomWindows,
        string role,
        bool sessionOuverte,
        string? nomSession,
        string? versionVigie)
    {
        lock (_verrou)
        {
            var cle = Cle(nomPoste, nomWindows);
            if (!_postes.TryGetValue(cle, out var entree))
            {
                entree = new EntreePostePresence
                {
                    NomPoste = string.IsNullOrWhiteSpace(nomPoste) ? nomWindows : nomPoste,
                    NomWindows = nomWindows,
                    Role = NormaliserRole(role),
                    Etat = EtatsPresence.Allume,
                };
                _postes[cle] = entree;
            }

            entree.Role = NormaliserRole(role);
            entree.Etat = EtatsPresence.Allume;
            entree.DernierContact = _horloge.GetUtcNow();
            entree.SessionOuverte = sessionOuverte;
            entree.NomSession = sessionOuverte ? nomSession : null;
            entree.VersionVigie = versionVigie;
            _changementEnAttente = true;
        }
    }

    public void NoterVeille(string nomPoste, string nomWindows)
    {
        lock (_verrou)
        {
            if (!_postes.TryGetValue(Cle(nomPoste, nomWindows), out var entree))
            {
                return;
            }

            entree.Etat = EtatsPresence.Veille;
            entree.DernierContact = _horloge.GetUtcNow();
            entree.SessionOuverte = false;
            entree.NomSession = null;
            _changementEnAttente = true;
        }
    }

    public void NoterArret(string nomPoste, string nomWindows)
    {
        lock (_verrou)
        {
            if (!_postes.TryGetValue(Cle(nomPoste, nomWindows), out var entree))
            {
                return;
            }

            entree.Etat = EtatsPresence.Eteint;
            entree.DernierContact = _horloge.GetUtcNow();
            entree.SessionOuverte = false;
            entree.NomSession = null;
            _changementEnAttente = true;
        }
    }

    public async Task DiffuserEtatImmediatAsync(SslStream ssl, CancellationToken annulation)
    {
        // Magasin.Etat est en mémoire, sans VerrouEtat. On lit quand même le fuseau
        // hors de _verrou pour ne pas tenir ce verrou pendant FindSystemTimeZoneById.
        var fuseau = ResoudreFuseauHorsVerrou();
        var payload = ConstruireCabinetEtat(fuseau);
        await FluxTrame.EcrireAsync(ssl, payload, annulation).ConfigureAwait(false);
    }

    public void Dispose()
    {
        if (_dispose)
        {
            return;
        }

        _dispose = true;
        _arret.Cancel();
        try
        {
            _boucleDiffusion?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
        }

        _arret.Dispose();
    }

    private async Task BoucleDiffusionAsync(CancellationToken annulation)
    {
        while (!annulation.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(LimitesProtocole.CabinetEtatCoalesce, _horloge, annulation).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (annulation.IsCancellationRequested)
            {
                return;
            }

            List<SessionCabinet> cibles;
            EnveloppeCanal? message;
            var fuseau = ResoudreFuseauHorsVerrou();
            lock (_verrou)
            {
                RafraichirInjoignablesSansVerrou();
                ActualiserServeurLocalSansVerrou();
                if (!_changementEnAttente)
                {
                    continue;
                }

                var maintenant = _horloge.GetUtcNow();
                if (maintenant - _dernierEnvoiEtat < LimitesProtocole.CabinetEtatCoalesce)
                {
                    continue;
                }

                message = ConstruireCabinetEtatSansVerrou(fuseau);
                _dernierEnvoiEtat = maintenant;
                _changementEnAttente = false;
                cibles = _sessions.ToList();
            }

            foreach (var session in cibles)
            {
                try
                {
                    await FluxTrame.EcrireAsync(session.Ssl, message!, annulation).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    RetirerSession(session.Ssl);
                }
            }
        }
    }

    private EnveloppeCanal ConstruireCabinetEtat(TimeZoneInfo fuseau)
    {
        lock (_verrou)
        {
            RafraichirInjoignablesSansVerrou();
            ActualiserServeurLocalSansVerrou();
            return ConstruireCabinetEtatSansVerrou(fuseau);
        }
    }

    private EnveloppeCanal ConstruireCabinetEtatSansVerrou(TimeZoneInfo fuseau)
    {
        var postes = _postes.Values
            .OrderBy(p => p.NomPoste, StringComparer.OrdinalIgnoreCase)
            .Select(p => new Dictionary<string, object?>
            {
                ["nomPoste"] = p.NomPoste,
                ["nomWindows"] = p.NomWindows,
                ["role"] = p.Role,
                ["etat"] = p.Etat,
                ["dernierContact"] = FormatageHorodatage.Formater(p.DernierContact, fuseau),
                ["sessionOuverte"] = p.SessionOuverte,
                ["nomSession"] = p.NomSession,
                ["versionVigie"] = p.VersionVigie,
            })
            .ToArray();

        return new EnveloppeCanal
        {
            V = LimitesProtocole.VersionCourante,
            Type = TypesProtocole.CabinetEtat,
            Id = Guid.NewGuid().ToString("D"),
            ReponseA = null,
            Donnees = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
            {
                ["mesureLe"] = FormatageHorodatage.Formater(_horloge.GetUtcNow(), fuseau),
                ["postes"] = postes,
                ["croises"] = Array.Empty<object>(),
            }),
        };
    }

    private TimeZoneInfo ResoudreFuseauHorsVerrou()
    {
        var idCabinet = _lireFuseauCabinet?.Invoke();
        return FormatageHorodatage.ResoudreFuseau(idCabinet, _horloge);
    }

    private void EnregistrerServeurLocal()
    {
        lock (_verrou)
        {
            ActualiserServeurLocalSansVerrou();
        }
    }

    private void ActualiserServeurLocalSansVerrou()
    {
        var cle = Cle(_nomPosteServeur, _nomWindowsServeur);
        if (!_postes.TryGetValue(cle, out var entree))
        {
            entree = new EntreePostePresence
            {
                NomPoste = _nomPosteServeur,
                NomWindows = _nomWindowsServeur,
                Role = "serveur",
                Etat = EtatsPresence.Allume,
            };
            _postes[cle] = entree;
        }

        entree.Etat = EtatsPresence.Allume;
        entree.DernierContact = _horloge.GetUtcNow();
        entree.VersionVigie = VersionVigie.Courante;
        entree.Role = "serveur";

        // Même détecteur que ClientPresence : sessions WTS, compatible Session 0.
        var (ouverte, nomSession) = LireSessionServeur();
        var nom = ouverte ? nomSession : null;
        if (entree.SessionOuverte != ouverte
            || !string.Equals(entree.NomSession, nom, StringComparison.Ordinal))
        {
            _changementEnAttente = true;
        }

        entree.SessionOuverte = ouverte;
        entree.NomSession = nom;
    }

    private (bool Ouverte, string? Nom) LireSessionServeur()
    {
        try
        {
            return _sessionInteractive.Lire();
        }
        catch (Exception)
        {
            return (false, null);
        }
    }

    private void RafraichirInjoignablesSansVerrou()
    {
        var maintenant = _horloge.GetUtcNow();
        foreach (var poste in _postes.Values)
        {
            if (poste.Role == "serveur")
            {
                continue;
            }

            if (poste.Etat != EtatsPresence.Allume || poste.DernierContact is null)
            {
                continue;
            }

            if (maintenant - poste.DernierContact.Value >= LimitesProtocole.PresenceDelaiAllume)
            {
                poste.Etat = EtatsPresence.Injoignable;
                _changementEnAttente = true;
            }
        }
    }

    private static string Cle(string nomPoste, string nomWindows)
    {
        if (!string.IsNullOrWhiteSpace(nomPoste))
        {
            return "p:" + nomPoste.Trim();
        }

        return "w:" + (nomWindows ?? "").Trim();
    }

    private static string NormaliserRole(string? role) =>
        role is "posteADistance" or "posteCabinet" or "serveur" or "posteUnique" or "posteAccesDistant"
            ? role
            : "posteCabinet";

    private static EntreePostePresence Cloner(EntreePostePresence source) => new()
    {
        NomPoste = source.NomPoste,
        NomWindows = source.NomWindows,
        Role = source.Role,
        Etat = source.Etat,
        DernierContact = source.DernierContact,
        SessionOuverte = source.SessionOuverte,
        NomSession = source.NomSession,
        VersionVigie = source.VersionVigie,
    };

    private sealed class SessionCabinet(SslStream ssl)
    {
        public SslStream Ssl { get; } = ssl;
    }
}
