using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Vigie.Core.Canal;
using Vigie.Core.Protocole;
using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Observateur = Vigie.Service.ObservateurAlimentation;

namespace Vigie.Service.Reseau;

/// <summary>
/// Boucle client : TLS mutuel, présence 30 s, veille/arrêt, reconnexion backoff,
/// cache <c>cabinet.etat</c> pour le canal local.
/// </summary>
public sealed class ClientPresence : ISourcePresenceLocale, IDisposable
{
    private readonly MagasinVigie _magasin;
    private readonly X509Certificate2 _certificatPoste;
    private readonly X509Certificate2 _certificatAutorite;
    private readonly TimeProvider _horloge;
    private readonly Observateur? _observateur;
    private readonly ILecteurSessionInteractive _sessionInteractive;
    private readonly int _portTcp;
    private readonly int _portUdp;
    private readonly object _verrou = new();
    private readonly List<EntreePostePresence> _postes = [];
    private CancellationTokenSource? _arret;
    private Task? _boucle;
    private Task? _lectureObservateur;
    private SslStream? _ssl;
    private DateTimeOffset _dernierContactServeur = DateTimeOffset.MinValue;
    private TimeSpan _delaiReconnexion = LimitesProtocole.DelaiReconnexionInitial;
    private int _dernierIndexObservateur;
    private readonly Dictionary<string, long> _dernierJournalParMotif = new(StringComparer.Ordinal);
    private bool _dispose;

    public ClientPresence(
        MagasinVigie magasin,
        X509Certificate2 certificatPoste,
        X509Certificate2 certificatAutorite,
        TimeProvider? horloge = null,
        Observateur? observateur = null,
        ILecteurSessionInteractive? sessionInteractive = null,
        int portTcp = 0,
        int portUdp = 0)
    {
        _magasin = magasin;
        _certificatPoste = certificatPoste;
        _certificatAutorite = certificatAutorite;
        _horloge = horloge ?? TimeProvider.System;
        _observateur = observateur;
        _sessionInteractive = sessionInteractive ?? new LecteurSessionInteractiveWindows();
        _portTcp = portTcp == 0 ? LimitesProtocole.PortTcp : portTcp;
        _portUdp = portUdp == 0 ? LimitesProtocole.PortUdp : portUdp;
    }

    /// <summary>Nombre de signaux <c>arret</c> envoyés (tests).</summary>
    public int SignauxArretEnvoyes { get; private set; }

    /// <summary>Nombre de reconnexions TLS réussies (tests).</summary>
    public int ConnexionsReussies { get; private set; }

    public bool ServeurJoignable
    {
        get
        {
            lock (_verrou)
            {
                if (_dernierContactServeur == DateTimeOffset.MinValue)
                {
                    return false;
                }

                return _horloge.GetUtcNow() - _dernierContactServeur < LimitesProtocole.ServeurInjoignableApres;
            }
        }
    }

    public IReadOnlyList<EntreePostePresence> ListerPostes()
    {
        lock (_verrou)
        {
            return _postes.Select(Cloner).ToArray();
        }
    }

    public void Demarrer()
    {
        if (_boucle is not null)
        {
            return;
        }

        _arret = new CancellationTokenSource();
        _boucle = Task.Run(() => BoucleAsync(_arret.Token));
        if (_observateur is not null)
        {
            _lectureObservateur = Task.Run(() => SurveillerAlimentationAsync(_arret.Token));
        }
    }

    public void Dispose()
    {
        if (_dispose)
        {
            return;
        }

        _dispose = true;
        _arret?.Cancel();
        try
        {
            _boucle?.Wait(TimeSpan.FromSeconds(3));
            _lectureObservateur?.Wait(TimeSpan.FromSeconds(1));
        }
        catch (AggregateException)
        {
        }

        FermerSsl();
        _arret?.Dispose();
    }

    private async Task BoucleAsync(CancellationToken annulation)
    {
        while (!annulation.IsCancellationRequested)
        {
            try
            {
                var hote = await ResoudreHoteAsync(annulation).ConfigureAwait(false);
                if (hote is null)
                {
                    await AttendreReconnexionAsync(annulation).ConfigureAwait(false);
                    continue;
                }

                await SessionAsync(hote, annulation).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (annulation.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                NoterEchec("boucle", ex, "connexion");
            }

            FermerSsl();
            await AttendreReconnexionAsync(annulation).ConfigureAwait(false);
        }
    }

    private async Task SessionAsync(string hote, CancellationToken annulation)
    {
        using var tcp = new TcpClient();
        var etape = "connexion";
        try
        {
            await tcp.ConnectAsync(hote, _portTcp, annulation).ConfigureAwait(false);
            await using var reseau = tcp.GetStream();
            var autorite = _certificatAutorite;
            await using var ssl = new SslStream(reseau, leaveInnerStreamOpen: false, (_, cert, chain, errors) =>
                ValidationCertificatCabinet.Valider(cert, chain, errors, autorite, revocation: null));

            etape = "poigneeTls";
            await ssl.AuthenticateAsClientAsync(
                LiaisonCanalTls.OptionsClientMutuel(hote, _certificatPoste, _certificatAutorite),
                annulation).ConfigureAwait(false);

            if (!ssl.IsMutuallyAuthenticated)
            {
                NoterEchec(etape, typeErreur: "pasMutuel", motif: "certificat");
                return;
            }

            await SessionOuverteAsync(ssl, hote, annulation).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (annulation.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            var motif = ex is AuthenticationException
                ? "certificat"
                : ExceptionReseau.EstErreurReseau(ex) ? "reseau" : "technique";
            NoterEchec(etape, ex, motif);
        }
    }

    private async Task SessionOuverteAsync(SslStream ssl, string hote, CancellationToken annulation)
    {

        lock (_verrou)
        {
            _ssl = ssl;
        }

        EnregistrerAdresse(hote);
        _delaiReconnexion = LimitesProtocole.DelaiReconnexionInitial;
        ConnexionsReussies++;

        var etat = _magasin.Etat;
        var role = etat.Role is "posteADistance" ? "posteADistance" : "posteCabinet";
        var nomPoste = string.IsNullOrWhiteSpace(etat.NomPoste) ? Environment.MachineName : etat.NomPoste;
        var ouverture = new EnveloppeCanal
        {
            V = LimitesProtocole.VersionCourante,
            Type = TypesProtocole.Ouverture,
            Id = Guid.NewGuid().ToString("D"),
            ReponseA = null,
            Donnees = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
            {
                ["versionProtocole"] = LimitesProtocole.VersionCourante,
                ["versionVigie"] = VersionVigie.Courante,
                ["nomPoste"] = nomPoste,
                ["nomWindows"] = Environment.MachineName,
                ["role"] = role,
            }),
        };
        await FluxTrame.EcrireAsync(ssl, ouverture, annulation).ConfigureAwait(false);

        var prochainPresence = _horloge.GetUtcNow();
        var rejets = new CompteurRejetsLiaison(_horloge);

        while (!annulation.IsCancellationRequested)
        {
            var maintenant = _horloge.GetUtcNow();
            if (maintenant >= prochainPresence)
            {
                await EnvoyerPresenceAsync(ssl, nomPoste, role, annulation).ConfigureAwait(false);
                prochainPresence = maintenant + LimitesProtocole.PresenceIntervalle;
            }

            using var ctsLecture = CancellationTokenSource.CreateLinkedTokenSource(annulation);
            ctsLecture.CancelAfter(TimeSpan.FromMilliseconds(500));
            try
            {
                var (issue, message) = await FluxTrame.LireMessageAsync(ssl, rejets, ctsLecture.Token).ConfigureAwait(false);
                if (issue == IssueLectureTrame.Ok && message is not null)
                {
                    TraiterMessageServeur(message);
                    NoterContactServeur();
                    continue;
                }

                if (issue == IssueLectureTrame.TropLong || rejets.Compte >= LimitesProtocole.RejetsAvantFermeture)
                {
                    return;
                }

                // Lecture interrompue hors timeout court : la liaison est morte.
                if (!ctsLecture.IsCancellationRequested)
                {
                    return;
                }
            }
            catch (OperationCanceledException) when (!annulation.IsCancellationRequested)
            {
                // Timeout de lecture court : continuer la boucle de présence.
            }
            catch (IOException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
        }
    }

    private async Task EnvoyerPresenceAsync(SslStream ssl, string nomPoste, string role, CancellationToken annulation)
    {
        var (sessionOuverte, nomSession) = LireSessionInteractive();
        var presence = new EnveloppeCanal
        {
            V = LimitesProtocole.VersionCourante,
            Type = TypesProtocole.Presence,
            Id = Guid.NewGuid().ToString("D"),
            ReponseA = null,
            Donnees = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
            {
                ["sessionOuverte"] = sessionOuverte,
                ["nomSession"] = nomSession,
                ["versionVigie"] = VersionVigie.Courante,
                ["role"] = role,
                ["heurePoste"] = Formater(_horloge.GetUtcNow()),
            }),
        };
        await FluxTrame.EcrireAsync(ssl, presence, annulation).ConfigureAwait(false);
        NoterContactServeur();
        _ = nomPoste;
    }

    private void TraiterMessageServeur(EnveloppeCanal message)
    {
        if (message.Type == TypesProtocole.PresenceReponse)
        {
            NoterContactServeur();
            return;
        }

        if (message.Type == TypesProtocole.OuvertureReponse)
        {
            EnregistrerNomWindowsServeur(LireChaine(message.Donnees, "nomWindowsServeur"));
            NoterContactServeur();
            return;
        }

        if (message.Type != TypesProtocole.CabinetEtat)
        {
            return;
        }

        if (!message.Donnees.TryGetProperty("postes", out var tableau) || tableau.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        var liste = new List<EntreePostePresence>();
        foreach (var element in tableau.EnumerateArray())
        {
            liste.Add(new EntreePostePresence
            {
                NomPoste = LireChaine(element, "nomPoste") ?? "",
                NomWindows = LireChaine(element, "nomWindows") ?? "",
                Role = LireChaine(element, "role") ?? "posteCabinet",
                Etat = LireChaine(element, "etat") ?? EtatsPresence.Injoignable,
                DernierContact = EssayerLireDate(element, "dernierContact"),
                SessionOuverte = element.TryGetProperty("sessionOuverte", out var s) && s.ValueKind == JsonValueKind.True,
                NomSession = LireChaine(element, "nomSession"),
                VersionVigie = LireChaine(element, "versionVigie"),
            });
        }

        lock (_verrou)
        {
            _postes.Clear();
            _postes.AddRange(liste);
        }
    }

    private async Task SurveillerAlimentationAsync(CancellationToken annulation)
    {
        while (!annulation.IsCancellationRequested && _observateur is not null)
        {
            try
            {
                await Task.Delay(TimeSpan.FromMilliseconds(200), _horloge, annulation).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (annulation.IsCancellationRequested)
            {
                return;
            }

            var evenements = _observateur.Evenements;
            while (_dernierIndexObservateur < evenements.Count)
            {
                var evt = evenements[_dernierIndexObservateur++];
                if (evt == EvenementCycle.Veille)
                {
                    await EnvoyerSignalAsync(TypesProtocole.Veille, annulation).ConfigureAwait(false);
                }
                else if (evt == EvenementCycle.Arret)
                {
                    await EnvoyerSignalAsync(TypesProtocole.Arret, annulation).ConfigureAwait(false);
                    SignauxArretEnvoyes++;
                }
                else if (evt is EvenementCycle.Demarrage or EvenementCycle.Reprise)
                {
                    _delaiReconnexion = LimitesProtocole.DelaiReconnexionInitial;
                    FermerSsl();
                }
            }
        }
    }

    private async Task EnvoyerSignalAsync(string type, CancellationToken annulation)
    {
        SslStream? ssl;
        lock (_verrou)
        {
            ssl = _ssl;
        }

        if (ssl is null)
        {
            return;
        }

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(annulation);
            cts.CancelAfter(LimitesProtocole.VeilleArretAttenteMax);
            var message = new EnveloppeCanal
            {
                V = LimitesProtocole.VersionCourante,
                Type = type,
                Id = Guid.NewGuid().ToString("D"),
                ReponseA = null,
                Donnees = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
                {
                    ["heurePoste"] = Formater(_horloge.GetUtcNow()),
                }),
            };
            await FluxTrame.EcrireAsync(ssl, message, cts.Token).ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Windows continue ; l'envoi est best-effort.
        }
    }

    private async Task<string?> ResoudreHoteAsync(CancellationToken annulation)
    {
        var etat = _magasin.Etat;
        var distant = etat.Role == "posteADistance";
        if (!string.IsNullOrWhiteSpace(etat.Appairage.AdresseServeur))
        {
            return etat.Appairage.AdresseServeur;
        }

        if (distant)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(etat.Appairage.NomWindowsServeur))
        {
            return etat.Appairage.NomWindowsServeur;
        }

        return await DecouvrirServeurAsync(annulation).ConfigureAwait(false);
    }

    private async Task<string?> DecouvrirServeurAsync(CancellationToken annulation)
    {
        try
        {
            using var udp = new UdpClient();
            udp.EnableBroadcast = true;
            var demande = DecouverteUdp.CreerDemande();
            await udp.SendAsync(demande, new IPEndPoint(IPAddress.Broadcast, _portUdp), annulation).ConfigureAwait(false);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(annulation);
            cts.CancelAfter(TimeSpan.FromSeconds(2));
            var reponse = await udp.ReceiveAsync(cts.Token).ConfigureAwait(false);
            if (DecouverteUdp.EssayerLireReponse(reponse.Buffer, out _, out _))
            {
                return reponse.RemoteEndPoint.Address.ToString();
            }
        }
        catch (Exception)
        {
        }

        return null;
    }

    private void EnregistrerAdresse(string hote)
    {
        _magasin.MettreAJourEtat(etat =>
        {
            if (!string.Equals(etat.Appairage.AdresseServeur, hote, StringComparison.OrdinalIgnoreCase))
            {
                etat.Appairage.AdresseServeur = hote;
            }
        });
    }

    private void EnregistrerNomWindowsServeur(string? nomWindowsServeur)
    {
        if (string.IsNullOrWhiteSpace(nomWindowsServeur))
        {
            return;
        }

        _magasin.MettreAJourEtat(etat =>
        {
            if (!string.Equals(etat.Appairage.NomWindowsServeur, nomWindowsServeur, StringComparison.OrdinalIgnoreCase))
            {
                etat.Appairage.NomWindowsServeur = nomWindowsServeur;
            }
        });
    }

    private void NoterContactServeur()
    {
        lock (_verrou)
        {
            _dernierContactServeur = _horloge.GetUtcNow();
        }
    }

    private async Task AttendreReconnexionAsync(CancellationToken annulation)
    {
        try
        {
            await Task.Delay(_delaiReconnexion, _horloge, annulation).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (annulation.IsCancellationRequested)
        {
            return;
        }

        var prochain = TimeSpan.FromTicks(Math.Min(
            _delaiReconnexion.Ticks * 2,
            LimitesProtocole.DelaiReconnexionPlafond.Ticks));
        _delaiReconnexion = prochain;
    }

    private void NoterEchec(string etape, Exception ex, string motif) =>
        NoterEchec(etape, ex.GetType().Name, motif);

    private void NoterEchec(string etape, string typeErreur, string motif)
    {
        var cle = etape + ";" + typeErreur + ";" + motif;
        var maintenant = Environment.TickCount64;
        lock (_verrou)
        {
            if (_dernierJournalParMotif.TryGetValue(cle, out var dernier)
                && maintenant - dernier < 5_000)
            {
                return;
            }

            _dernierJournalParMotif[cle] = maintenant;
        }

        _magasin.Journal.Noter(
            "Presence mTLS ; " + etape + " ; " + typeErreur + " ; " + motif + ".");
    }

    private void FermerSsl()
    {
        lock (_verrou)
        {
            try
            {
                _ssl?.Dispose();
            }
            catch (Exception)
            {
            }

            _ssl = null;
        }
    }

    private (bool Ouverte, string? Nom) LireSessionInteractive()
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

    private static string? LireChaine(JsonElement element, string nom)
    {
        if (!element.TryGetProperty(nom, out var v) || v.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return v.GetString();
    }

    private static DateTimeOffset? EssayerLireDate(JsonElement element, string nom)
    {
        var texte = LireChaine(element, nom);
        if (texte is null)
        {
            return null;
        }

        return DateTimeOffset.TryParse(texte, out var date) ? date : null;
    }

    private static string Formater(DateTimeOffset valeur)
    {
        var local = valeur.ToOffset(TimeSpan.FromHours(4));
        var tronque = new DateTimeOffset(
            local.Year, local.Month, local.Day, local.Hour, local.Minute, local.Second, local.Offset);
        return tronque.ToString("yyyy-MM-dd'T'HH:mm:sszzz");
    }
}
