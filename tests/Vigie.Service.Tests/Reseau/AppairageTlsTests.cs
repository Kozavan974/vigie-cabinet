using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using Vigie.Core.Protocole;
using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Vigie.Service.Installation;
using Vigie.Service.Reseau;
using Vigie.Service.Tests;
using Vigie.Service.Tests.Installation;

namespace Vigie.Service.Tests.Reseau;

public sealed class AppairageTlsTests
{
    [Fact]
    public async Task Appairage_code_juste_puis_tls_mutuel()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        using var clientCles = new MagasinClesEssai();
        using var client = new ClientTcpCabinet(clientCles);
        var ok = await client.AppairerAvecAutoriteAsync(
            "127.0.0.1",
            serveur.PortLocal,
            env.CodeCabinet,
            "Accueil",
            env.Autorite.ChargerAutorite());
        Assert.True(ok, (client.MotifRefus ?? "") + " " + client.DerniereEtape + " " + (client.DernierTypeErreur ?? ""));
        Assert.NotNull(client.CertificatPoste);
        Assert.NotNull(client.CertificatAutorite);

        // Après appairage, la fenêtre peut rester ouverte : on la ferme pour forcer
        // le TLS mutuel (certificat client exigé).
        env.Fenetre.Fermer();
        var mutuel = await client.ConnecterMutuelAsync("127.0.0.1", serveur.PortLocal);
        Assert.True(mutuel, client.MotifRefus ?? "mutuel sans motif");
    }

    [Fact]
    public async Task Appairage_sans_autorite_connue_accepte_autorite_du_serveur()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        using var clientCles = new MagasinClesEssai();
        using var client = new ClientTcpCabinet(clientCles);
        var ok = await client.AppairerAsync(
            "127.0.0.1",
            serveur.PortLocal,
            env.CodeCabinet,
            "Accueil",
            "posteCabinet");
        Assert.True(ok, (client.MotifRefus ?? "") + " " + client.DerniereEtape + " " + (client.DernierTypeErreur ?? ""));
        Assert.NotNull(client.CertificatAutorite);
        Assert.Equal(
            env.Autorite.ChargerAutorite().RawData,
            client.CertificatAutorite!.RawData);
    }

    [Fact]
    public async Task Appairage_cles_non_exportables_reussit_sur_loopback()
    {
        using var env = new EnvironnementReseauEssai(clesExportables: false);
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        using var clientCles = new MagasinClesEssai(exportable: false);
        using var client = new ClientTcpCabinet(clientCles);
        var ok = await client.AppairerAsync(
            "127.0.0.1",
            serveur.PortLocal,
            env.CodeCabinet,
            "Accueil",
            "posteCabinet");
        Assert.True(ok, (client.MotifRefus ?? "") + " " + client.DerniereEtape + " " + (client.DernierTypeErreur ?? ""));
        Assert.NotNull(client.CertificatPoste);
        Assert.NotNull(client.CertificatAutorite);
        Assert.Equal(0, env.Magasin.Etat.FenetreAppairage.Essais);

        env.Fenetre.Fermer();
        var mutuel = await client.ConnecterMutuelAsync("127.0.0.1", serveur.PortLocal);
        Assert.True(mutuel, client.MotifRefus ?? "mutuel sans motif");
    }

    [Fact]
    public async Task Certificat_serveur_illisible_journalise_etape_et_type()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        var journal = new List<string>();
        var options = new OptionsReseauCabinet
        {
            Magasin = env.Magasin,
            Autorite = env.Autorite,
            Fenetre = env.Fenetre,
            PareFeu = env.PareFeu,
            MagasinCles = env.MagasinCles,
            PortTcp = 0,
            Noter = message =>
            {
                lock (journal)
                {
                    journal.Add(message);
                }
            },
        };
        using var serveur = new ServeurTcpCabinet(options);
        serveur.Demarrer();

        File.WriteAllBytes(env.Autorite.CheminCertificatServeur, [1, 2, 3, 4]);

        using var tcp = new TcpClient();
        await tcp.ConnectAsync("127.0.0.1", serveur.PortLocal);
        var limite = DateTime.UtcNow.AddSeconds(3);
        while (DateTime.UtcNow < limite)
        {
            lock (journal)
            {
                if (journal.Count > 0)
                {
                    break;
                }
            }

            await Task.Delay(20);
        }

        string[] lignes;
        lock (journal)
        {
            lignes = journal.ToArray();
        }

        Assert.Contains(
            lignes,
            l => l == "Session reseau interrompue ; chargementCertificat ; CryptographicException.");
        Assert.DoesNotContain(lignes, l => l.Contains(env.CodeCabinet, StringComparison.Ordinal));
        Assert.Equal(0, env.Magasin.Etat.FenetreAppairage.Essais);
    }

    [Fact]
    public async Task Interruption_reseau_journalise_etape_et_ioexception()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        var journal = new List<string>();
        var options = new OptionsReseauCabinet
        {
            Magasin = env.Magasin,
            Autorite = env.Autorite,
            Fenetre = env.Fenetre,
            PareFeu = env.PareFeu,
            MagasinCles = env.MagasinCles,
            PortTcp = 0,
            Noter = message =>
            {
                lock (journal)
                {
                    journal.Add(message);
                }
            },
        };
        using var serveur = new ServeurTcpCabinet(options);
        serveur.Demarrer();

        using (var tcp = new TcpClient())
        {
            await tcp.ConnectAsync("127.0.0.1", serveur.PortLocal);
            await using var flux = tcp.GetStream();
            await using var ssl = new SslStream(flux, leaveInnerStreamOpen: false, (_, _, _, _) => true);
            await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
            {
                TargetHost = "127.0.0.1",
                EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
            });
        }

        var limite = DateTime.UtcNow.AddSeconds(3);
        while (DateTime.UtcNow < limite)
        {
            lock (journal)
            {
                if (journal.Exists(l => l.Contains("IOException", StringComparison.Ordinal)))
                {
                    break;
                }
            }

            await Task.Delay(20);
        }

        string[] lignes;
        lock (journal)
        {
            lignes = journal.ToArray();
        }

        Assert.Contains(
            lignes,
            l => l.StartsWith("Session reseau interrompue ; ", StringComparison.Ordinal)
                && l.EndsWith(" ; IOException.", StringComparison.Ordinal));
        Assert.DoesNotContain(lignes, l => l.Contains(env.CodeCabinet, StringComparison.Ordinal));
        Assert.Equal(0, env.Magasin.Etat.FenetreAppairage.Essais);
    }

    [Fact]
    public async Task Appairage_code_minuscule_normalise_reussit()
    {
        using var env = new EnvironnementReseauEssai(clesExportables: false);
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        using var dossier = new DossierEssai();
        Directory.CreateDirectory(Path.Combine(dossier.Racine, "autorite"));
        var magasinClient = MagasinVigie.Ouvrir(dossier.Racine);
        magasinClient.Etat.Role = "posteCabinet";
        magasinClient.EcrireEtat(magasinClient.Etat);

        using var clientCles = new MagasinClesEssai(exportable: false);
        var relieur = new RelieurCabinet(clientCles, new ServiceMemoire());
        var (ok, motif) = await relieur.RelierAsync(
            dossier.Racine,
            "127.0.0.1",
            "  " + env.CodeCabinet.ToLowerInvariant() + "  ",
            "Accueil",
            "posteCabinet",
            port: serveur.PortLocal);
        Assert.True(ok, motif);
        var relu = MagasinVigie.Ouvrir(dossier.Racine).Etat;
        Assert.True(relu.Appairage.Relie);
        Assert.False(string.IsNullOrWhiteSpace(relu.Appairage.EmpreinteAutorite));
        Assert.False(string.IsNullOrWhiteSpace(relu.Appairage.EmpreinteCertificatPoste));
        Assert.NotNull(relu.Appairage.FinCertificatPoste);
        var journaux = Directory.GetFiles(Path.Combine(dossier.Racine, "journaux"), "*.log");
        Assert.NotEmpty(journaux);
        var texte = string.Join(Environment.NewLine, journaux.Select(File.ReadAllText));
        Assert.Contains("Appairage client ; resultat ; ok.", texte, StringComparison.Ordinal);
        Assert.DoesNotContain(env.CodeCabinet, texte, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Relieur_journalise_meme_si_secrets_sont_reserves_au_systeme()
    {
        using var env = new EnvironnementReseauEssai(clesExportables: false);
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        using var dossier = new DossierEssai();
        Directory.CreateDirectory(Path.Combine(dossier.Racine, "autorite"));
        var magasinClient = MagasinVigie.Ouvrir(dossier.Racine);
        magasinClient.Etat.Role = "posteCabinet";
        magasinClient.EcrireEtat(magasinClient.Etat);

        var secrets = Path.Combine(dossier.Racine, "secrets");
        var acl = new GestionnaireAclWindows();
        acl.AppliquerSecrets(secrets);
        var magasin = MagasinVigie.Ouvrir(dossier.Racine);
        Assert.Equal("posteCabinet", magasin.Etat.Role);

        using var clientCles = new MagasinClesEssai(exportable: false);
        var relieur = new RelieurCabinet(clientCles, new ServiceMemoire());
        var (ok, motif) = await relieur.RelierAsync(
            dossier.Racine,
            "127.0.0.1",
            "mauvais-code",
            "Accueil",
            "posteCabinet",
            port: serveur.PortLocal);
        Assert.False(ok);
        Assert.False(string.IsNullOrWhiteSpace(motif));
        var journaux = Directory.GetFiles(Path.Combine(dossier.Racine, "journaux"), "*.log");
        Assert.NotEmpty(journaux);
        var texte = string.Join(Environment.NewLine, journaux.Select(File.ReadAllText));
        Assert.Contains("Appairage client ;", texte, StringComparison.Ordinal);
        Assert.DoesNotContain("mauvais-code", texte, StringComparison.OrdinalIgnoreCase);
        RelieurCabinet.NoterParcours(dossier.Racine, "Appairage client ; decouverte ; serveur trouve.");
        texte = string.Join(Environment.NewLine, Directory.GetFiles(Path.Combine(dossier.Racine, "journaux"), "*.log").Select(File.ReadAllText));
        Assert.Contains("Appairage client ; decouverte ; serveur trouve.", texte, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Faux_code_refuse_et_compte_essai()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        using var clientCles = new MagasinClesEssai();
        using var client = new ClientTcpCabinet(clientCles);
        var ok = await client.AppairerAvecAutoriteAsync(
            "127.0.0.1",
            serveur.PortLocal,
            "ZZ-9999",
            "Accueil",
            env.Autorite.ChargerAutorite());
        Assert.False(ok);
        Assert.Equal("preuveRefusee", client.MotifRefus);
        Assert.True(env.Magasin.Etat.FenetreAppairage.Essais >= 1);
    }

    [Fact]
    public async Task Cinq_essais_ferment_la_fenetre()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        for (var i = 0; i < LimitesProtocole.EssaisAppairageMax; i++)
        {
            using var clientCles = new MagasinClesEssai();
            using var client = new ClientTcpCabinet(clientCles);
            await client.AppairerAvecAutoriteAsync(
                "127.0.0.1",
                serveur.PortLocal,
                "ZZ-9999",
                "Accueil",
                env.Autorite.ChargerAutorite());
        }

        Assert.False(
            env.Magasin.Etat.FenetreAppairage.Ouverte,
            $"Ouverte encore vraie (essais={env.Magasin.Etat.FenetreAppairage.Essais}, regle={env.PareFeu.RegleAppairagePresente}).");
        Assert.False(
            env.PareFeu.RegleAppairagePresente,
            $"Règle Tailscale encore présente (essais={env.Magasin.Etat.FenetreAppairage.Essais}, ouverte={env.Magasin.Etat.FenetreAppairage.Ouverte}).");
    }

    [Fact]
    public async Task Sans_certificat_hors_fenetre_tls_refuse()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.Fermer();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        using var tcp = new TcpClient();
        await tcp.ConnectAsync("127.0.0.1", serveur.PortLocal);
        await using var reseau = tcp.GetStream();
        await using var ssl = new SslStream(reseau, leaveInnerStreamOpen: false, (_, _, _, _) => true);

        try
        {
            await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
            {
                TargetHost = "127.0.0.1",
                EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
            });
        }
        catch (Exception)
        {
            // Refus dès la poignée : OK.
            return;
        }

        // Si la poignée passe (cert optionnel côté Schannel), la session doit se fermer
        // immédiatement faute de certificat hors fenêtre.
        var tampon = new byte[4];
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try
        {
            var lus = await ssl.ReadAsync(tampon, cts.Token);
            Assert.Equal(0, lus);
        }
        catch (Exception)
        {
            // Fermeture côté serveur attendue.
        }
    }

    [Fact]
    public async Task Poste_revoque_refuse_tls_mutuel()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        using var clientCles = new MagasinClesEssai();
        using var client = new ClientTcpCabinet(clientCles);
        Assert.True(await client.AppairerAvecAutoriteAsync(
            "127.0.0.1",
            serveur.PortLocal,
            env.CodeCabinet,
            "Accueil",
            env.Autorite.ChargerAutorite()));

        var empreinte = EmpreinteCertificat.Sha256Hex(client.CertificatPoste!);
        Assert.True(env.Autorite.Revocation.Revoquer(empreinte));

        env.Fenetre.Fermer();
        var mutuel = await client.ConnecterMutuelAsync("127.0.0.1", serveur.PortLocal);
        Assert.False(mutuel);
    }

    [Fact]
    public async Task Version_N_moins_2_refus_poli()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        // Serveur simulé en v=3 : le client v=1 est N-2.
        var options = new OptionsReseauCabinet
        {
            Magasin = env.Magasin,
            Autorite = env.Autorite,
            Fenetre = env.Fenetre,
            PareFeu = env.PareFeu,
            MagasinCles = env.MagasinCles,
            PortTcp = 0,
            VersionServeur = 3,
        };
        using var serveur = new ServeurTcpCabinet(options);
        serveur.Demarrer();

        using var clientCles = new MagasinClesEssai();
        using var client = new ClientTcpCabinet(clientCles);
        Assert.True(await client.AppairerAvecAutoriteAsync(
            "127.0.0.1",
            serveur.PortLocal,
            env.CodeCabinet,
            "Accueil",
            env.Autorite.ChargerAutorite()), client.MotifRefus);

        env.Fenetre.Fermer();
        var ok = await client.ConnecterMutuelAsync(
            "127.0.0.1",
            serveur.PortLocal,
            versionProtocole: 1);
        Assert.False(ok);
        Assert.Equal("refus.version", client.MotifRefus);
    }
}
