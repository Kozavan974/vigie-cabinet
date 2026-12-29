using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Vigie.Core.Canal;
using Vigie.Core.Protocole;
using Vigie.Core.Securite;
using VersionVigie = Vigie.Core.Canal.VersionVigie;

namespace Vigie.Service.Reseau;

/// <summary>
/// Écoute TCP 47851. Sans certificat client : uniquement si la fenêtre d'appairage
/// est ouverte, et seulement les messages <c>appairage.*</c>. Sinon refus immédiat.
/// </summary>
public sealed class ServeurTcpCabinet : IDisposable
{
    private readonly OptionsReseauCabinet _options;
    private TcpListener? _ecoute;
    private CancellationTokenSource? _arret;
    private Task? _boucle;
    private readonly List<Task> _sessions = [];
    private readonly object _verrou = new();
    private readonly Dictionary<string, long> _dernierJournalIoParEtape = new(StringComparer.Ordinal);

    public ServeurTcpCabinet(OptionsReseauCabinet options)
    {
        _options = options;
    }

    public int PortLocal { get; private set; }

    public void Demarrer()
    {
        if (_ecoute is not null)
        {
            return;
        }

        // Port 0 = éphémère (tests). Production : toutes interfaces.
        _ecoute = _options.PortTcp == 0
            ? new TcpListener(IPAddress.Loopback, 0)
            : new TcpListener(IPAddress.Any, _options.PortTcp);
        _ecoute.Start();
        PortLocal = ((IPEndPoint)_ecoute.LocalEndpoint).Port;
        _arret = new CancellationTokenSource();
        _boucle = Task.Run(() => AccepterAsync(_arret.Token));
    }

    public void Dispose()
    {
        var arret = _arret;
        if (arret is null)
        {
            return;
        }

        _arret = null;
        try
        {
            arret.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        try
        {
            _ecoute?.Stop();
        }
        catch (SocketException)
        {
        }

        try
        {
            _boucle?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
        }

        lock (_verrou)
        {
            Task.WaitAll(_sessions.ToArray(), TimeSpan.FromSeconds(2));
            _sessions.Clear();
        }

        arret.Dispose();
        _ecoute = null;
    }

    private async Task AccepterAsync(CancellationToken annulation)
    {
        while (!annulation.IsCancellationRequested && _ecoute is not null)
        {
            try
            {
                var client = await _ecoute.AcceptTcpClientAsync(annulation).ConfigureAwait(false);
                var tache = Task.Run(() => GererClientAsync(client, annulation), annulation);
                lock (_verrou)
                {
                    _sessions.Add(tache);
                    _sessions.RemoveAll(t => t.IsCompleted);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (SocketException)
            {
                if (annulation.IsCancellationRequested)
                {
                    return;
                }
            }
        }
    }

    private async Task GererClientAsync(TcpClient client, CancellationToken annulation)
    {
        using (client)
        {
            var etape = "chargementCertificat";
            bool? certClient = null;
            try
            {
                await using var reseau = client.GetStream();
                // Capture au début de la poignée : hors fenêtre, aucun cert client = refus.
                var fenetreOuverteAuHandshake = _options.Fenetre.EstOuverte;
                var certServeur = _options.Autorite.ChargerServeur();
                var autorite = _options.Autorite.ChargerAutorite();

                etape = "poigneeTls";
                await using var ssl = new SslStream(reseau, leaveInnerStreamOpen: false);
                var chaineServeur = new X509Certificate2Collection { autorite };
                var optionsServeur = new SslServerAuthenticationOptions
                {
                    ServerCertificateContext = SslStreamCertificateContext.Create(
                        certServeur,
                        chaineServeur,
                        offline: true),
                    // Toujours demander le certificat dès la poignée (TLS 1.3).
                    // L'absence n'est tolérée que pendant la fenêtre d'appairage.
                    ClientCertificateRequired = true,
                    EnabledSslProtocols = LiaisonCanalTls.Protocoles,
                    CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
                    RemoteCertificateValidationCallback = (sender, cert, chain, errors) =>
                    {
                        if (cert is null)
                        {
                            // Vigilance : sans certificat client, seulement pendant la fenêtre.
                            return fenetreOuverteAuHandshake;
                        }

                        return ValidationCertificatCabinet.Valider(
                            cert,
                            chain,
                            errors,
                            autorite,
                            _options.Autorite.Revocation);
                    },
                };

                await ssl.AuthenticateAsServerAsync(optionsServeur, annulation).ConfigureAwait(false);

                var aCertClient = ssl.RemoteCertificate is not null;
                certClient = aCertClient;
                var mode = aCertClient ? ModeLiaison.Cabinet : ModeLiaison.Appairage;

                // Vigilance : hors fenêtre, une liaison sans cert client est refusée.
                if (mode == ModeLiaison.Appairage && !_options.Fenetre.EstOuverte)
                {
                    _options.Noter?.Invoke("Liaison sans certificat refusee : fenetre fermee.");
                    return;
                }

                var rejets = new CompteurRejetsLiaison(_options.Horloge);
                if (mode == ModeLiaison.Appairage)
                {
                    etape = "sessionAppairage";
                    await SessionAppairageAsync(ssl, rejets, annulation).ConfigureAwait(false);
                }
                else
                {
                    etape = "sessionCabinet";
                    _options.Hub?.EnregistrerSession(ssl);
                    try
                    {
                        await SessionCabinetAsync(ssl, rejets, annulation).ConfigureAwait(false);
                    }
                    finally
                    {
                        _options.Hub?.RetirerSession(ssl);
                    }
                }
            }
            catch (AuthenticationException)
            {
                _options.Noter?.Invoke("Poignee TLS refusee.");
            }
            catch (IOException)
            {
                NoterIoInterrompue(etape, certClient);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                _options.Noter?.Invoke(
                    "Session reseau interrompue ; " + etape + " ; " + ex.GetType().Name + ".");
            }
        }
    }

    internal void NoterIoInterrompue(string etape) => NoterIoInterrompue(etape, certClient: null);

    internal void NoterIoInterrompue(string etape, bool? certClient)
    {
        var maintenant = Environment.TickCount64;
        lock (_verrou)
        {
            if (_dernierJournalIoParEtape.TryGetValue(etape, out var dernier)
                && maintenant - dernier < 5_000)
            {
                return;
            }

            _dernierJournalIoParEtape[etape] = maintenant;
        }

        var cert = certClient is true ? "oui" : certClient is false ? "non" : null;
        var message = cert is null
            ? "Session reseau interrompue ; " + etape + " ; IOException."
            : "Session reseau interrompue ; " + etape + " ; IOException ; certClient=" + cert + ".";
        _options.Noter?.Invoke(message);
    }

    private async Task SessionAppairageAsync(SslStream ssl, CompteurRejetsLiaison rejets, CancellationToken annulation)
    {
        EtatSrpServeur? etatSrp = null;
        byte[]? aClient = null;
        var nomPoste = "Poste";

        while (!annulation.IsCancellationRequested)
        {
            if (!_options.Fenetre.EstOuverte)
            {
                return;
            }

            var (issue, message) = await FluxTrame.LireMessageAsync(ssl, rejets, annulation).ConfigureAwait(false);
            if (issue == IssueLectureTrame.TropLong || rejets.Compte >= LimitesProtocole.RejetsAvantFermeture)
            {
                return;
            }

            if (issue != IssueLectureTrame.Ok || message is null)
            {
                if (rejets.Compte >= LimitesProtocole.RejetsAvantFermeture)
                {
                    return;
                }

                continue;
            }

            // Strict : mode Appairage = uniquement appairage.*
            if (!TypesProtocole.EstAppairage(message.Type))
            {
                if (rejets.NoterRejet() || rejets.Compte >= LimitesProtocole.RejetsAvantFermeture)
                {
                    return;
                }

                continue;
            }

            if (message.Type == TypesProtocole.AppairageClient)
            {
                if (!AutoriteCabinet.EssayerLireVerificateur(_options.Magasin.Secrets, out var sel, out var verificateur))
                {
                    await EnvoyerRefusAsync(ssl, message.Id, "fenetreFermee", annulation).ConfigureAwait(false);
                    return;
                }

                aClient = EchangeSrp.DepuisBase64(LireChaine(message.Donnees, "a"));
                nomPoste = LireChaine(message.Donnees, "nomPoste") ?? Environment.MachineName;
                etatSrp = EchangeSrp.CreerServeur(sel, verificateur);
                using var autoritePublique = _options.Autorite.ChargerAutorite();
                var reponse = EnveloppeCanal.Reponse(
                    TypesProtocole.AppairageServeur,
                    message.Id,
                    JsonSerializer.SerializeToElement(new Dictionary<string, object?>
                    {
                        ["sel"] = EchangeSrp.VersBase64(etatSrp.Sel),
                        ["b"] = EchangeSrp.VersBase64(etatSrp.B),
                        ["certificatAutorite"] = Convert.ToBase64String(autoritePublique.Export(X509ContentType.Cert)),
                    }));
                await FluxTrame.EcrireAsync(ssl, reponse, annulation).ConfigureAwait(false);
                continue;
            }

            if (message.Type == TypesProtocole.AppairagePreuve)
            {
                if (etatSrp is null || aClient is null || aClient.Length == 0)
                {
                    _options.Fenetre.CompterEssaiEtPeutContinuer();
                    await EnvoyerRefusAsync(ssl, message.Id, "preuveRefusee", annulation).ConfigureAwait(false);
                    return;
                }

                var m1 = EchangeSrp.DepuisBase64(LireChaine(message.Donnees, "m1"));
                var hmacRecu = EchangeSrp.DepuisBase64(LireChaine(message.Donnees, "hmac"));
                var csr = EchangeSrp.DepuisBase64(LireChaine(message.Donnees, "demandeCertificat"));

                if (!EchangeSrp.VerifierM1EtCalculerM2(etatSrp, aClient, m1, out var m2, out var cleSession))
                {
                    _options.Fenetre.CompterEssaiEtPeutContinuer();
                    await EnvoyerRefusAsync(ssl, message.Id, "preuveRefusee", annulation).ConfigureAwait(false);
                    return;
                }

                var liaison = LiaisonCanalTls.LireLiaisonPointDeTerminaison(ssl);
                var autorite = _options.Autorite.ChargerAutorite();
                var hmacAttendu = EchangeSrp.HmacClient(cleSession, liaison, autorite.RawData, csr);
                if (!EchangeSrp.HmacEgaux(hmacAttendu, hmacRecu))
                {
                    _options.Fenetre.CompterEssaiEtPeutContinuer();
                    await EnvoyerRefusAsync(ssl, message.Id, "preuveRefusee", annulation).ConfigureAwait(false);
                    return;
                }

                X509Certificate2 certPoste;
                try
                {
                    certPoste = _options.Autorite.EmmettrePoste(csr, nomPoste);
                }
                catch (Exception)
                {
                    _options.Fenetre.CompterEssaiEtPeutContinuer();
                    await EnvoyerRefusAsync(ssl, message.Id, "preuveRefusee", annulation).ConfigureAwait(false);
                    return;
                }

                var hmacServeur = EchangeSrp.HmacServeur(cleSession, liaison, autorite.RawData, certPoste.RawData);
                var resultat = EnveloppeCanal.Reponse(
                    TypesProtocole.AppairageResultat,
                    message.Id,
                    JsonSerializer.SerializeToElement(new Dictionary<string, object?>
                    {
                        ["m2"] = EchangeSrp.VersBase64(m2),
                        ["hmac"] = EchangeSrp.VersBase64(hmacServeur),
                        ["certificatPoste"] = Convert.ToBase64String(certPoste.Export(X509ContentType.Cert)),
                        ["certificatAutorite"] = Convert.ToBase64String(autorite.Export(X509ContentType.Cert)),
                        ["nomPoste"] = nomPoste,
                    }));
                await FluxTrame.EcrireAsync(ssl, resultat, annulation).ConfigureAwait(false);
                return;
            }

            if (message.Type == TypesProtocole.AppairageRefus)
            {
                return;
            }
        }
    }

    private async Task SessionCabinetAsync(SslStream ssl, CompteurRejetsLiaison rejets, CancellationToken annulation)
    {
        var nomPoste = "";
        var nomWindows = "";
        var role = "posteCabinet";

        while (!annulation.IsCancellationRequested)
        {
            var (issue, message) = await FluxTrame.LireMessageAsync(ssl, rejets, annulation).ConfigureAwait(false);
            if (issue == IssueLectureTrame.TropLong || rejets.Compte >= LimitesProtocole.RejetsAvantFermeture)
            {
                return;
            }

            if (issue != IssueLectureTrame.Ok || message is null)
            {
                if (rejets.Compte >= LimitesProtocole.RejetsAvantFermeture)
                {
                    return;
                }

                continue;
            }

            if (TypesProtocole.EstAppairage(message.Type))
            {
                if (rejets.NoterRejet())
                {
                    return;
                }

                continue;
            }

            if (!TypesProtocole.EstConnu(message.Type))
            {
                if (rejets.NoterRejet())
                {
                    return;
                }

                continue;
            }

            if (message.Type == TypesProtocole.Ouverture)
            {
                var versionClient = message.V;
                var issueVersion = ValidationVersion.Evaluer(versionClient, _options.VersionServeur);
                if (issueVersion == IssueVersionProtocole.TropAncienne)
                {
                    var refus = EnveloppeCanal.Reponse(
                        TypesProtocole.RefusVersion,
                        message.Id,
                        JsonSerializer.SerializeToElement(new Dictionary<string, object?>
                        {
                            ["versionAccepteeMin"] = Math.Max(1, _options.VersionServeur - 1),
                            ["versionClient"] = versionClient,
                        }));
                    await FluxTrame.EcrireAsync(ssl, refus, annulation).ConfigureAwait(false);
                    continue;
                }

                nomPoste = LireChaine(message.Donnees, "nomPoste") ?? "";
                nomWindows = LireChaine(message.Donnees, "nomWindows") ?? "";
                role = LireChaine(message.Donnees, "role") ?? "posteCabinet";
                _options.Hub?.NoterOuverture(nomPoste, nomWindows, role);

                var ok = EnveloppeCanal.Reponse(
                    TypesProtocole.OuvertureReponse,
                    message.Id,
                    JsonSerializer.SerializeToElement(new Dictionary<string, object?>
                    {
                        ["versionProtocole"] = _options.VersionServeur,
                        ["versionVigie"] = VersionVigie.Courante,
                        ["nomWindowsServeur"] = Environment.MachineName,
                    }));
                await FluxTrame.EcrireAsync(ssl, ok, annulation).ConfigureAwait(false);
                if (_options.Hub is not null)
                {
                    await _options.Hub.DiffuserEtatImmediatAsync(ssl, annulation).ConfigureAwait(false);
                }

                continue;
            }

            if (message.Type == TypesProtocole.Presence)
            {
                var sessionOuverte = message.Donnees.TryGetProperty("sessionOuverte", out var so)
                    && so.ValueKind == JsonValueKind.True;
                var nomSession = LireChaine(message.Donnees, "nomSession");
                var versionVigie = LireChaine(message.Donnees, "versionVigie");
                var rolePresence = LireChaine(message.Donnees, "role") ?? role;
                _options.Hub?.NoterPresence(nomPoste, nomWindows, rolePresence, sessionOuverte, nomSession, versionVigie);

                var reponse = EnveloppeCanal.Reponse(
                    TypesProtocole.PresenceReponse,
                    message.Id,
                    JsonSerializer.SerializeToElement(new Dictionary<string, object?>
                    {
                        ["heureServeur"] = FormaterHorodatage(_options.Horloge.GetUtcNow()),
                    }));
                await FluxTrame.EcrireAsync(ssl, reponse, annulation).ConfigureAwait(false);
                continue;
            }

            if (message.Type == TypesProtocole.Veille)
            {
                _options.Hub?.NoterVeille(nomPoste, nomWindows);
                continue;
            }

            if (message.Type == TypesProtocole.Arret)
            {
                _options.Hub?.NoterArret(nomPoste, nomWindows);
                continue;
            }

            if (message.Type == TypesProtocole.Depart)
            {
                return;
            }
        }
    }

    private static string FormaterHorodatage(DateTimeOffset valeur)
    {
        var local = valeur.ToOffset(TimeSpan.FromHours(4));
        var tronque = new DateTimeOffset(
            local.Year, local.Month, local.Day, local.Hour, local.Minute, local.Second, local.Offset);
        return tronque.ToString("yyyy-MM-dd'T'HH:mm:sszzz");
    }

    private static async Task EnvoyerRefusAsync(SslStream ssl, string idDemande, string motif, CancellationToken annulation)
    {
        var refus = EnveloppeCanal.Reponse(
            TypesProtocole.AppairageRefus,
            idDemande,
            JsonSerializer.SerializeToElement(new Dictionary<string, object?> { ["motif"] = motif }));
        await FluxTrame.EcrireAsync(ssl, refus, annulation).ConfigureAwait(false);
    }

    private static string? LireChaine(JsonElement donnees, string nom)
    {
        if (!donnees.TryGetProperty(nom, out var v) || v.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return v.GetString();
    }
}
