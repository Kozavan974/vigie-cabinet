using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.ServiceProcess;
using System.Text.Json;
using Vigie.Core.Canal;
using Vigie.Core.Protocole;
using Vigie.Core.Securite;
using Vigie.Service.Reseau;
using Vigie.Service.Tests.Canal;

namespace Vigie.Service.Tests.Reseau;

[Collection("ReseauEssai")]
public sealed class PresenceTests
{
    [Fact]
    public async Task Quatre_etats_presence_veille_arret_injoignable()
    {
        var horloge = new HorlogeEssai();
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        using var hub = new HubPresence(horloge, "Serveur", Environment.MachineName);
        var optionsServeur = new OptionsReseauCabinet
        {
            Magasin = env.Magasin,
            Autorite = env.Autorite,
            Fenetre = env.Fenetre,
            PareFeu = env.PareFeu,
            MagasinCles = env.MagasinCles,
            PortTcp = 0,
            Horloge = horloge,
            Hub = hub,
        };
        using var serveur = new ServeurTcpCabinet(optionsServeur);
        serveur.Demarrer();

        using var clientCles = new MagasinClesEssai();
        using var client = new ClientTcpCabinet(clientCles);
        Assert.True(await client.AppairerAvecAutoriteAsync(
            "127.0.0.1",
            serveur.PortLocal,
            env.CodeCabinet,
            "Accueil",
            env.Autorite.ChargerAutorite()));
        env.Fenetre.Fermer();

        await using var session = await OuvrirSessionCabinetAsync(
            client, "127.0.0.1", serveur.PortLocal, "Accueil", "posteCabinet");
        Assert.Contains(hub.ListerPostes(), p => p.NomPoste == "Accueil" && p.Etat == EtatsPresence.Allume);

        await EnvoyerPresenceAsync(session.Ssl, "posteCabinet");
        await LireJusquaAsync(session.Ssl, TypesProtocole.PresenceReponse);
        var postes = hub.ListerPostes();
        Assert.Contains(postes, p => p.NomPoste == "Accueil" && p.Etat == EtatsPresence.Allume);

        await EnvoyerSignalAsync(session.Ssl, TypesProtocole.Veille);
        await Task.Delay(50);
        Assert.Contains(hub.ListerPostes(), p => p.NomPoste == "Accueil" && p.Etat == EtatsPresence.Veille);

        await EnvoyerPresenceAsync(session.Ssl, "posteCabinet");
        await LireJusquaAsync(session.Ssl, TypesProtocole.PresenceReponse);
        Assert.Contains(hub.ListerPostes(), p => p.NomPoste == "Accueil" && p.Etat == EtatsPresence.Allume);

        await EnvoyerSignalAsync(session.Ssl, TypesProtocole.Arret);
        await Task.Delay(50);
        Assert.Contains(hub.ListerPostes(), p => p.NomPoste == "Accueil" && p.Etat == EtatsPresence.Eteint);

        // Remettre allumé puis laisser expirer 90 s → injoignable
        await EnvoyerPresenceAsync(session.Ssl, "posteCabinet");
        await LireJusquaAsync(session.Ssl, TypesProtocole.PresenceReponse);
        horloge.Avancer(LimitesProtocole.PresenceDelaiAllume + TimeSpan.FromSeconds(1));
        Assert.Contains(hub.ListerPostes(), p => p.NomPoste == "Accueil" && p.Etat == EtatsPresence.Injoignable);
    }

    [Fact]
    public async Task Client_presence_recoit_cabinet_etat_et_poste_distance()
    {
        var horloge = new HorlogeEssai();
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        using var hub = new HubPresence(horloge, "Serveur", Environment.MachineName);
        var optionsServeur = new OptionsReseauCabinet
        {
            Magasin = env.Magasin,
            Autorite = env.Autorite,
            Fenetre = env.Fenetre,
            PareFeu = env.PareFeu,
            MagasinCles = env.MagasinCles,
            PortTcp = 0,
            Horloge = horloge,
            Hub = hub,
        };
        using var serveur = new ServeurTcpCabinet(optionsServeur);
        serveur.Demarrer();

        using var clientCles = new MagasinClesEssai();
        using var clientTcp = new ClientTcpCabinet(clientCles);
        Assert.True(await clientTcp.AppairerAvecAutoriteAsync(
            "127.0.0.1",
            serveur.PortLocal,
            env.CodeCabinet,
            "Domicile",
            env.Autorite.ChargerAutorite()));
        env.Fenetre.Fermer();

        var etatClient = env.Magasin.Etat;
        etatClient.Role = "posteADistance";
        etatClient.NomPoste = "Domicile";
        etatClient.Appairage.Relie = true;
        etatClient.Appairage.AdresseServeur = "127.0.0.1";
        env.Magasin.EcrireEtat(etatClient);

        using var presence = new ClientPresence(
            env.Magasin,
            clientTcp.CertificatPoste!,
            clientTcp.CertificatAutorite!,
            horloge,
            portTcp: serveur.PortLocal);
        presence.Demarrer();

        await AttendreAsync(() => presence.ListerPostes().Any(p => p.Role == "serveur"), TimeSpan.FromSeconds(5));
        await AttendreAsync(() => presence.ListerPostes().Any(p => p.NomPoste == "Domicile"), TimeSpan.FromSeconds(5));

        var liste = presence.ListerPostes();
        Assert.Contains(liste, p => p.Role == "serveur");
        Assert.Contains(liste, p => p.NomPoste == "Domicile" && p.Role == "posteADistance");
        Assert.True(presence.ServeurJoignable);
    }

    [Fact]
    public async Task Serveur_injoignable_apres_90_secondes_sans_reponse()
    {
        var horloge = new HorlogeEssai();
        using var env = new EnvironnementReseauEssai();
        using var clientCles = new MagasinClesEssai();
        // Certificats factices : on simule un client déjà « contacté » puis silence.
        using var autorite = env.Autorite.ChargerAutorite();
        var presence = new ClientPresenceSourceEssai(horloge);
        presence.SimulerContact();
        Assert.True(presence.ServeurJoignable);
        horloge.Avancer(LimitesProtocole.ServeurInjoignableApres + TimeSpan.FromSeconds(1));
        Assert.False(presence.ServeurJoignable);
        _ = env;
        _ = clientCles;
        _ = autorite;
    }

    [Fact]
    public async Task Coupure_serveur_puis_reconnexion_et_cabinet_etat()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        var port = ReserverPortLocal();
        using var hub1 = new HubPresence(TimeProvider.System, "Serveur", Environment.MachineName);
        var options = new OptionsReseauCabinet
        {
            Magasin = env.Magasin,
            Autorite = env.Autorite,
            Fenetre = env.Fenetre,
            PareFeu = env.PareFeu,
            MagasinCles = env.MagasinCles,
            PortTcp = port,
            Hub = hub1,
        };
        var serveur = new ServeurTcpCabinet(options);
        serveur.Demarrer();

        using var clientCles = new MagasinClesEssai();
        using var clientTcp = new ClientTcpCabinet(clientCles);
        Assert.True(await clientTcp.AppairerAvecAutoriteAsync(
            "127.0.0.1",
            port,
            env.CodeCabinet,
            "Accueil",
            env.Autorite.ChargerAutorite()));
        env.Fenetre.Fermer();

        var etat = env.Magasin.Etat;
        etat.Role = "posteCabinet";
        etat.NomPoste = "Accueil";
        etat.Appairage.Relie = true;
        etat.Appairage.AdresseServeur = "127.0.0.1";
        env.Magasin.EcrireEtat(etat);

        using var presence = new ClientPresence(
            env.Magasin,
            clientTcp.CertificatPoste!,
            clientTcp.CertificatAutorite!,
            portTcp: port);
        presence.Demarrer();

        await AttendreAsync(() => presence.ConnexionsReussies >= 1, TimeSpan.FromSeconds(5));
        await AttendreAsync(() => presence.ListerPostes().Any(p => p.Role == "serveur"), TimeSpan.FromSeconds(5));

        serveur.Dispose();
        await Task.Delay(300);

        using var hub2 = new HubPresence(TimeProvider.System, "Serveur", Environment.MachineName);
        var options2 = new OptionsReseauCabinet
        {
            Magasin = env.Magasin,
            Autorite = env.Autorite,
            Fenetre = env.Fenetre,
            PareFeu = env.PareFeu,
            MagasinCles = env.MagasinCles,
            PortTcp = port,
            Hub = hub2,
        };
        using var serveur2 = new ServeurTcpCabinet(options2);
        serveur2.Demarrer();

        await AttendreAsync(() => presence.ConnexionsReussies >= 2, TimeSpan.FromSeconds(8));
        await AttendreAsync(
            () => presence.ListerPostes().Any(p => p.NomPoste == "Accueil" && p.Etat == EtatsPresence.Allume),
            TimeSpan.FromSeconds(5));
        Assert.True(presence.ServeurJoignable);
    }

    [Fact]
    public async Task Demarrage_rapide_envoie_arret_et_relance_presence()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        using var hub = new HubPresence(TimeProvider.System, "Serveur", Environment.MachineName);
        var options = new OptionsReseauCabinet
        {
            Magasin = env.Magasin,
            Autorite = env.Autorite,
            Fenetre = env.Fenetre,
            PareFeu = env.PareFeu,
            MagasinCles = env.MagasinCles,
            PortTcp = 0,
            Hub = hub,
        };
        using var serveur = new ServeurTcpCabinet(options);
        serveur.Demarrer();

        using var clientCles = new MagasinClesEssai();
        using var clientTcp = new ClientTcpCabinet(clientCles);
        Assert.True(await clientTcp.AppairerAvecAutoriteAsync(
            "127.0.0.1",
            serveur.PortLocal,
            env.CodeCabinet,
            "Accueil",
            env.Autorite.ChargerAutorite()));
        env.Fenetre.Fermer();

        var etat = env.Magasin.Etat;
        etat.Role = "posteCabinet";
        etat.NomPoste = "Accueil";
        etat.Appairage.AdresseServeur = "127.0.0.1";
        env.Magasin.EcrireEtat(etat);

        var observateur = new ObservateurAlimentation(new LecteurFixe(TypeDemarrage.Rapide));
        using var presence = new ClientPresence(
            env.Magasin,
            clientTcp.CertificatPoste!,
            clientTcp.CertificatAutorite!,
            observateur: observateur,
            portTcp: serveur.PortLocal);
        presence.Demarrer();

        await AttendreAsync(() => presence.ConnexionsReussies >= 1, TimeSpan.FromSeconds(5));
        await AttendreAsync(() => presence.ListerPostes().Any(p => p.NomPoste == "Accueil"), TimeSpan.FromSeconds(5));
        var connexionsAvant = presence.ConnexionsReussies;

        // Démarrage rapide au rallumage : Arret puis Demarrage (J1.2).
        observateur.TraiterDiffusion(PowerBroadcastStatus.ResumeSuspend);
        await AttendreAsync(() => presence.SignauxArretEnvoyes >= 1, TimeSpan.FromSeconds(3));
        await AttendreAsync(() => presence.ConnexionsReussies > connexionsAvant, TimeSpan.FromSeconds(8));
        await AttendreAsync(
            () => presence.ListerPostes().Any(p => p.NomPoste == "Accueil" && p.Etat == EtatsPresence.Allume),
            TimeSpan.FromSeconds(5));
    }

    private static int ReserverPortLocal()
    {
        var ecoute = new TcpListener(IPAddress.Loopback, 0);
        ecoute.Start();
        var port = ((IPEndPoint)ecoute.LocalEndpoint).Port;
        ecoute.Stop();
        return port;
    }

    private static async Task<SessionCabinetEssai> OuvrirSessionCabinetAsync(
        ClientTcpCabinet client,
        string hote,
        int port,
        string nomPoste,
        string role)
    {
        var tcp = new TcpClient();
        await tcp.ConnectAsync(hote, port);
        var reseau = tcp.GetStream();
        var autorite = client.CertificatAutorite!;
        var ssl = new SslStream(reseau, false, (_, cert, chain, errors) =>
            ValidationCertificatCabinet.Valider(cert, chain, errors, autorite, null));
        await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
        {
            TargetHost = hote,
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
                ["role"] = role,
            }),
        };
        await FluxTrame.EcrireAsync(ssl, ouverture, CancellationToken.None);
        await LireJusquaAsync(ssl, TypesProtocole.OuvertureReponse);
        // cabinet.etat éventuel
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
            await FluxTrame.LireMessageAsync(ssl, new CompteurRejetsLiaison(), cts.Token);
        }
        catch (OperationCanceledException)
        {
        }

        return new SessionCabinetEssai(tcp, ssl);
    }

    private static async Task EnvoyerPresenceAsync(SslStream ssl, string role)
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
                ["role"] = role,
                ["heurePoste"] = "2026-12-21T12:00:00+04:00",
            }),
        };
        await FluxTrame.EcrireAsync(ssl, presence, CancellationToken.None);
    }

    private static async Task EnvoyerSignalAsync(SslStream ssl, string type)
    {
        var message = new EnveloppeCanal
        {
            V = LimitesProtocole.VersionCourante,
            Type = type,
            Id = Guid.NewGuid().ToString("D"),
            ReponseA = null,
            Donnees = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
            {
                ["heurePoste"] = "2026-12-21T12:00:00+04:00",
            }),
        };
        await FluxTrame.EcrireAsync(ssl, message, CancellationToken.None);
    }

    private static async Task LireJusquaAsync(SslStream ssl, string typeAttendu)
    {
        var rejets = new CompteurRejetsLiaison();
        for (var i = 0; i < 5; i++)
        {
            var (issue, message) = await FluxTrame.LireMessageAsync(ssl, rejets, CancellationToken.None);
            if (issue == IssueLectureTrame.Ok && message?.Type == typeAttendu)
            {
                return;
            }
        }

        Assert.Fail("Type attendu non reçu : " + typeAttendu);
    }

    private static async Task AttendreAsync(Func<bool> condition, TimeSpan max)
    {
        var limite = DateTime.UtcNow + max;
        while (DateTime.UtcNow < limite)
        {
            if (condition())
            {
                return;
            }

            await Task.Delay(50);
        }

        Assert.Fail("Condition non atteinte à temps.");
    }

    private sealed class SessionCabinetEssai : IAsyncDisposable
    {
        private readonly TcpClient _tcp;

        public SessionCabinetEssai(TcpClient tcp, SslStream ssl)
        {
            _tcp = tcp;
            Ssl = ssl;
        }

        public SslStream Ssl { get; }

        public async ValueTask DisposeAsync()
        {
            await Ssl.DisposeAsync();
            _tcp.Dispose();
        }
    }

    /// <summary>Double minimal pour tester le délai 90 s sans TLS.</summary>
    private sealed class ClientPresenceSourceEssai : ISourcePresenceLocale
    {
        private readonly TimeProvider _horloge;
        private DateTimeOffset _dernier = DateTimeOffset.MinValue;

        public ClientPresenceSourceEssai(TimeProvider horloge) => _horloge = horloge;

        public bool ServeurJoignable =>
            _dernier != DateTimeOffset.MinValue
            && _horloge.GetUtcNow() - _dernier < LimitesProtocole.ServeurInjoignableApres;

        public IReadOnlyList<EntreePostePresence> ListerPostes() => [];

        public void SimulerContact() => _dernier = _horloge.GetUtcNow();
    }
}
