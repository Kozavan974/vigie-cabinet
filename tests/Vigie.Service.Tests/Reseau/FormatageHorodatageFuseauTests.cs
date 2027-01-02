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
using Vigie.Service.Reseau;
using Vigie.Service.Tests.Canal;

namespace Vigie.Service.Tests.Reseau;

[Collection("ReseauEssai")]
public sealed class FormatageHorodatageFuseauTests
{
    [Fact]
    public void HorlogeEssai_sans_fuseau_garde_le_fuseau_local_par_defaut()
    {
        var horloge = new HorlogeEssai();
        Assert.Equal(TimeZoneInfo.Local.Id, horloge.LocalTimeZone.Id);
    }

    [Theory]
    [InlineData("maurice")]
    [InlineData("romance-janvier")]
    [InlineData("romance-juillet")]
    [InlineData("repli-local")]
    public async Task HubPresence_cabinet_etat_suit_le_fuseau(string scenario)
    {
        var cas = PreparerCas(scenario);
        using var env = new EnvironnementReseauEssai();
        DefinirFuseauCabinet(env.Magasin, cas.IdCabinet);
        env.Fenetre.OuvrirAjoutPoste();
        using var hub = new HubPresence(
            cas.Horloge,
            "Serveur",
            Environment.MachineName,
            lireFuseauCabinet: () => env.Magasin.Etat.Cabinet.Fuseau);
        using var serveur = DemarrerServeur(env, cas.Horloge, hub);

        using var clientCles = new MagasinClesEssai();
        using var client = new ClientTcpCabinet(clientCles);
        Assert.True(
            await client.AppairerAvecAutoriteAsync(
                "127.0.0.1",
                serveur.PortLocal,
                env.CodeCabinet,
                "Accueil",
                env.Autorite.ChargerAutorite()),
            client.MotifRefus);
        env.Fenetre.Fermer();

        await using var session = await OuvrirEtLireCabinetEtatAsync(
            client, serveur.PortLocal, "Accueil");
        Assert.Equal(cas.HorodatageAttendu, session.MesureLe);
        Assert.Equal(cas.HorodatageAttendu, session.DernierContactServeur);
    }

    [Theory]
    [InlineData("maurice")]
    [InlineData("romance-janvier")]
    [InlineData("romance-juillet")]
    [InlineData("repli-local")]
    public async Task ServeurTcpCabinet_heureServeur_suit_le_fuseau(string scenario)
    {
        var cas = PreparerCas(scenario);
        using var env = new EnvironnementReseauEssai();
        DefinirFuseauCabinet(env.Magasin, cas.IdCabinet);
        env.Fenetre.OuvrirAjoutPoste();
        using var hub = new HubPresence(
            cas.Horloge,
            "Serveur",
            Environment.MachineName,
            lireFuseauCabinet: () => env.Magasin.Etat.Cabinet.Fuseau);
        using var serveur = DemarrerServeur(env, cas.Horloge, hub);

        using var clientCles = new MagasinClesEssai();
        using var client = new ClientTcpCabinet(clientCles);
        Assert.True(
            await client.AppairerAvecAutoriteAsync(
                "127.0.0.1",
                serveur.PortLocal,
                env.CodeCabinet,
                "Accueil",
                env.Autorite.ChargerAutorite()),
            client.MotifRefus);
        env.Fenetre.Fermer();

        await using var session = await OuvrirEtLireCabinetEtatAsync(
            client, serveur.PortLocal, "Accueil");
        await EnvoyerPresenceAsync(session.Ssl);
        var reponse = await LireTypeAsync(session.Ssl, TypesProtocole.PresenceReponse);
        Assert.Equal(cas.HorodatageAttendu, LireChaine(reponse.Donnees, "heureServeur"));
    }

    [Theory]
    [InlineData("maurice")]
    [InlineData("romance-janvier")]
    [InlineData("romance-juillet")]
    [InlineData("repli-local")]
    public async Task ClientPresence_heurePoste_suit_le_fuseau(string scenario)
    {
        var cas = PreparerCas(scenario);
        using var env = new EnvironnementReseauEssai();
        DefinirFuseauCabinet(env.Magasin, cas.IdCabinet);
        env.Fenetre.OuvrirAjoutPoste();
        using var serveurAppairage = DemarrerServeur(env, cas.Horloge, hub: null);

        using var clientCles = new MagasinClesEssai();
        using var clientTcp = new ClientTcpCabinet(clientCles);
        Assert.True(
            await clientTcp.AppairerAvecAutoriteAsync(
                "127.0.0.1",
                serveurAppairage.PortLocal,
                env.CodeCabinet,
                "Accueil",
                env.Autorite.ChargerAutorite()),
            clientTcp.MotifRefus);
        env.Fenetre.Fermer();
        serveurAppairage.Dispose();

        var etat = env.Magasin.Etat;
        etat.Role = "posteCabinet";
        etat.NomPoste = "Accueil";
        etat.Appairage.Relie = true;
        etat.Appairage.AdresseServeur = "127.0.0.1";
        env.Magasin.EcrireEtat(etat);

        using var capture = new CapturePresenceEssai(env);
        capture.Demarrer();

        using var presence = new ClientPresence(
            env.Magasin,
            clientTcp.CertificatPoste!,
            clientTcp.CertificatAutorite!,
            cas.Horloge,
            portTcp: capture.PortLocal);
        presence.Demarrer();

        var heurePoste = await capture.AttendreHeurePosteAsync(TimeSpan.FromSeconds(8));
        Assert.Equal(cas.HorodatageAttendu, heurePoste);
    }

    private static CasFuseau PreparerCas(string scenario)
    {
        var romance = TrouverFuseau("Romance Standard Time")
            ?? TimeZoneInfo.CreateCustomTimeZone(
                "Romance Essai",
                TimeSpan.FromHours(1),
                "Romance Essai",
                "Romance Essai");
        var maurice = TrouverFuseau("Mauritius Standard Time")
            ?? TimeZoneInfo.CreateCustomTimeZone(
                "Maurice Essai",
                TimeSpan.FromHours(4),
                "Maurice Essai",
                "Maurice Essai");

        var idMaurice = TrouverFuseau("Mauritius Standard Time") is null ? "" : "Mauritius Standard Time";
        var idRomance = TrouverFuseau("Romance Standard Time") is null ? "" : "Romance Standard Time";

        return scenario switch
        {
            "maurice" => CreerCas(
                new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero),
                maurice,
                idMaurice,
                fuseauLocal: string.IsNullOrEmpty(idMaurice) ? maurice : romance),
            "romance-janvier" => CreerCas(
                new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero),
                romance,
                idRomance,
                fuseauLocal: string.IsNullOrEmpty(idRomance) ? romance : maurice),
            "romance-juillet" => CreerCas(
                new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero),
                romance,
                idRomance,
                fuseauLocal: string.IsNullOrEmpty(idRomance) ? romance : maurice),
            "repli-local" => CreerCas(
                new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero),
                maurice,
                idCabinet: "FuseauInexistantEssai",
                fuseauLocal: maurice),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Scénario inconnu."),
        };
    }

    private static CasFuseau CreerCas(
        DateTimeOffset utc,
        TimeZoneInfo fuseauAttendu,
        string idCabinet,
        TimeZoneInfo fuseauLocal)
    {
        var horloge = new HorlogeEssai(utc, fuseauLocal);
        var zone = string.IsNullOrWhiteSpace(idCabinet) || idCabinet == "FuseauInexistantEssai"
            ? fuseauLocal
            : fuseauAttendu;
        return new CasFuseau(horloge, idCabinet, FormaterAttendu(utc, zone));
    }

    private static string FormaterAttendu(DateTimeOffset utc, TimeZoneInfo fuseau)
    {
        var local = TimeZoneInfo.ConvertTime(utc, fuseau);
        var tronque = new DateTimeOffset(
            local.Year, local.Month, local.Day, local.Hour, local.Minute, local.Second, local.Offset);
        return tronque.ToString("yyyy-MM-dd'T'HH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static TimeZoneInfo? TrouverFuseau(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (TimeZoneNotFoundException)
        {
            return null;
        }
        catch (InvalidTimeZoneException)
        {
            return null;
        }
    }

    private static void DefinirFuseauCabinet(MagasinVigie magasin, string idCabinet)
    {
        var etat = magasin.Etat;
        etat.Cabinet.Fuseau = idCabinet;
        Assert.True(magasin.EcrireEtat(etat));
    }

    private static ServeurTcpCabinet DemarrerServeur(
        EnvironnementReseauEssai env,
        TimeProvider horloge,
        HubPresence? hub)
    {
        var serveur = new ServeurTcpCabinet(new OptionsReseauCabinet
        {
            Magasin = env.Magasin,
            Autorite = env.Autorite,
            Fenetre = env.Fenetre,
            PareFeu = env.PareFeu,
            MagasinCles = env.MagasinCles,
            PortTcp = 0,
            Horloge = horloge,
            Hub = hub,
        });
        serveur.Demarrer();
        return serveur;
    }

    private static async Task<SessionCabinetEtatEssai> OuvrirEtLireCabinetEtatAsync(
        ClientTcpCabinet client,
        int port,
        string nomPoste)
    {
        var tcp = new TcpClient();
        await tcp.ConnectAsync("127.0.0.1", port);
        var reseau = tcp.GetStream();
        var autorite = client.CertificatAutorite!;
        var ssl = new SslStream(reseau, false, (_, cert, chain, errors) =>
            ValidationCertificatCabinet.Valider(cert, chain, errors, autorite, null));
        await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
        {
            TargetHost = "127.0.0.1",
            ClientCertificates = new X509CertificateCollection { client.CertificatPoste! },
            EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
            CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
            LocalCertificateSelectionCallback = (_, _, locaux, _, _) =>
                locaux.Count > 0 ? locaux[0] : client.CertificatPoste,
        });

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
                ["role"] = "posteCabinet",
            }),
        };
        await FluxTrame.EcrireAsync(ssl, ouverture, CancellationToken.None);
        await LireTypeAsync(ssl, TypesProtocole.OuvertureReponse);
        var etat = await LireTypeAsync(ssl, TypesProtocole.CabinetEtat);
        var mesureLe = LireChaine(etat.Donnees, "mesureLe");
        string? dernierContact = null;
        if (etat.Donnees.TryGetProperty("postes", out var postes) && postes.ValueKind == JsonValueKind.Array)
        {
            foreach (var poste in postes.EnumerateArray())
            {
                if (LireChaine(poste, "role") == "serveur")
                {
                    dernierContact = LireChaine(poste, "dernierContact");
                    break;
                }
            }
        }

        return new SessionCabinetEtatEssai(tcp, ssl, mesureLe, dernierContact);
    }

    private static async Task EnvoyerPresenceAsync(SslStream ssl)
    {
        var presence = new EnveloppeCanal
        {
            V = LimitesProtocole.VersionCourante,
            Type = TypesProtocole.Presence,
            Id = Guid.NewGuid().ToString("D"),
            ReponseA = null,
            Donnees = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
            {
                ["sessionOuverte"] = true,
                ["nomSession"] = "Dr Test",
                ["versionVigie"] = VersionVigie.Courante,
                ["role"] = "posteCabinet",
                ["heurePoste"] = "2026-01-15T16:00:00+04:00",
            }),
        };
        await FluxTrame.EcrireAsync(ssl, presence, CancellationToken.None);
    }

    private static async Task<EnveloppeCanal> LireTypeAsync(SslStream ssl, string typeAttendu)
    {
        var rejets = new CompteurRejetsLiaison();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        for (var i = 0; i < 6; i++)
        {
            var (issue, message) = await FluxTrame.LireMessageAsync(ssl, rejets, cts.Token);
            if (issue == IssueLectureTrame.Ok && message?.Type == typeAttendu)
            {
                return message;
            }
        }

        Assert.Fail("Type attendu non reçu : " + typeAttendu);
        throw new InvalidOperationException("Type attendu non reçu.");
    }

    private static string? LireChaine(JsonElement element, string nom)
    {
        if (!element.TryGetProperty(nom, out var v) || v.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return v.GetString();
    }

    private sealed record CasFuseau(HorlogeEssai Horloge, string IdCabinet, string HorodatageAttendu);

    private sealed class SessionCabinetEtatEssai : IAsyncDisposable
    {
        private readonly TcpClient _tcp;

        public SessionCabinetEtatEssai(
            TcpClient tcp,
            SslStream ssl,
            string? mesureLe,
            string? dernierContactServeur)
        {
            _tcp = tcp;
            Ssl = ssl;
            MesureLe = mesureLe;
            DernierContactServeur = dernierContactServeur;
        }

        public SslStream Ssl { get; }

        public string? MesureLe { get; }

        public string? DernierContactServeur { get; }

        public async ValueTask DisposeAsync()
        {
            await Ssl.DisposeAsync();
            _tcp.Dispose();
        }
    }

    private sealed class CapturePresenceEssai : IDisposable
    {
        private readonly EnvironnementReseauEssai _env;
        private readonly TcpListener _ecoute;
        private readonly CancellationTokenSource _arret = new();
        private readonly TaskCompletionSource<string> _heurePoste = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private Task? _boucle;

        public CapturePresenceEssai(EnvironnementReseauEssai env)
        {
            _env = env;
            _ecoute = new TcpListener(IPAddress.Loopback, 0);
        }

        public int PortLocal { get; private set; }

        public void Demarrer()
        {
            _ecoute.Start();
            PortLocal = ((IPEndPoint)_ecoute.LocalEndpoint).Port;
            _boucle = Task.Run(() => AccepterAsync(_arret.Token));
        }

        public async Task<string> AttendreHeurePosteAsync(TimeSpan max)
        {
            using var cts = new CancellationTokenSource(max);
            await using var _ = cts.Token.Register(() => _heurePoste.TrySetCanceled(cts.Token));
            return await _heurePoste.Task.WaitAsync(cts.Token);
        }

        public void Dispose()
        {
            _arret.Cancel();
            try
            {
                _ecoute.Stop();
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

            _arret.Dispose();
        }

        private async Task AccepterAsync(CancellationToken annulation)
        {
            using var certServeur = _env.Autorite.ChargerServeur();
            using var autorite = _env.Autorite.ChargerAutorite();
            while (!annulation.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await _ecoute.AcceptTcpClientAsync(annulation);
                }
                catch (Exception) when (annulation.IsCancellationRequested)
                {
                    return;
                }

                _ = Task.Run(() => LirePresenceAsync(client, certServeur, autorite, annulation), annulation);
            }
        }

        private async Task LirePresenceAsync(
            TcpClient client,
            X509Certificate2 certServeur,
            X509Certificate2 autorite,
            CancellationToken annulation)
        {
            using (client)
            {
                await using var reseau = client.GetStream();
                await using var ssl = new SslStream(reseau, leaveInnerStreamOpen: false);
                var options = new SslServerAuthenticationOptions
                {
                    ServerCertificateContext = SslStreamCertificateContext.Create(
                        certServeur,
                        new X509Certificate2Collection { autorite },
                        offline: true),
                    ClientCertificateRequired = true,
                    EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                    CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
                    RemoteCertificateValidationCallback = (_, cert, chain, errors) =>
                        cert is not null
                        && ValidationCertificatCabinet.Valider(cert, chain, errors, autorite, null),
                };
                await ssl.AuthenticateAsServerAsync(options, annulation);

                var rejets = new CompteurRejetsLiaison();
                while (!annulation.IsCancellationRequested)
                {
                    var (issue, message) = await FluxTrame.LireMessageAsync(ssl, rejets, annulation);
                    if (issue != IssueLectureTrame.Ok || message is null)
                    {
                        return;
                    }

                    if (message.Type == TypesProtocole.Ouverture)
                    {
                        var ok = EnveloppeCanal.Reponse(
                            TypesProtocole.OuvertureReponse,
                            message.Id,
                            JsonSerializer.SerializeToElement(new Dictionary<string, object?>
                            {
                                ["versionProtocole"] = LimitesProtocole.VersionCourante,
                                ["versionVigie"] = VersionVigie.Courante,
                                ["nomWindowsServeur"] = Environment.MachineName,
                            }));
                        await FluxTrame.EcrireAsync(ssl, ok, annulation);
                        continue;
                    }

                    if (message.Type == TypesProtocole.Presence)
                    {
                        var heure = LireChaine(message.Donnees, "heurePoste");
                        if (!string.IsNullOrWhiteSpace(heure))
                        {
                            _heurePoste.TrySetResult(heure);
                        }

                        var reponse = EnveloppeCanal.Reponse(
                            TypesProtocole.PresenceReponse,
                            message.Id,
                            JsonSerializer.SerializeToElement(new Dictionary<string, object?>
                            {
                                ["heureServeur"] = heure,
                            }));
                        await FluxTrame.EcrireAsync(ssl, reponse, annulation);
                    }
                }
            }
        }
    }
}
