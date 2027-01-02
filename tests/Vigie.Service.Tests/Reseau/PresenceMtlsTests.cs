using Vigie.Core.Protocole;
using Vigie.Core.Securite;
using Vigie.Service.Reseau;

namespace Vigie.Service.Tests.Reseau;

[Collection("ReseauEssai")]
public sealed class PresenceMtlsTests
{
    [Fact]
    public async Task ClientPresence_mtls_fenetre_ouverte_enregistre_le_poste()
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

        // La fenêtre reste ouverte : le serveur doit quand même demander le certificat.
        Assert.True(env.Fenetre.EstOuverte);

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
            portTcp: serveur.PortLocal);
        presence.Demarrer();

        await AttendreAsync(() => presence.ConnexionsReussies >= 1, TimeSpan.FromSeconds(5));
        await AttendreAsync(
            () => hub.ListerPostes().Any(p => p.NomPoste == "Accueil" && p.Etat == EtatsPresence.Allume),
            TimeSpan.FromSeconds(5));
        Assert.True(presence.ServeurJoignable);
        Assert.Contains(hub.ListerPostes(), p => p.NomPoste == "Accueil");
    }

    [Fact]
    public async Task Certificat_d_une_autre_autorite_reste_refuse()
    {
        using var env = new EnvironnementReseauEssai();
        using var autre = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        autre.Fenetre.OuvrirAjoutPoste();
        using var hub = new HubPresence(TimeProvider.System, "Serveur", Environment.MachineName);
        using var serveur = new ServeurTcpCabinet(new OptionsReseauCabinet
        {
            Magasin = env.Magasin,
            Autorite = env.Autorite,
            Fenetre = env.Fenetre,
            PareFeu = env.PareFeu,
            MagasinCles = env.MagasinCles,
            PortTcp = 0,
            Hub = hub,
        });
        serveur.Demarrer();
        using var serveurAutre = new ServeurTcpCabinet(autre.Options);
        serveurAutre.Demarrer();

        using var cles = new MagasinClesEssai();
        using var client = new ClientTcpCabinet(cles);
        Assert.True(await client.AppairerAvecAutoriteAsync(
            "127.0.0.1",
            serveurAutre.PortLocal,
            autre.CodeCabinet,
            "Intrus",
            autre.Autorite.ChargerAutorite()));

        var mutuel = await client.ConnecterMutuelAsync("127.0.0.1", serveur.PortLocal);
        Assert.False(mutuel);
        Assert.DoesNotContain(hub.ListerPostes(), p => p.NomPoste == "Intrus");
    }

    [Fact]
    public async Task Echec_mtls_journalise_sans_secret_et_borne()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        using var clientCles = new MagasinClesEssai();
        using var clientTcp = new ClientTcpCabinet(clientCles);
        Assert.True(await clientTcp.AppairerAvecAutoriteAsync(
            "127.0.0.1",
            serveur.PortLocal,
            env.CodeCabinet,
            "Accueil",
            env.Autorite.ChargerAutorite()));
        serveur.Dispose();
        var portFerme = serveur.PortLocal;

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
            portTcp: portFerme);
        presence.Demarrer();
        await AttendreAsync(
            () => LireJournaux(env.Dossier).Contains("Presence mTLS ;", StringComparison.Ordinal),
            TimeSpan.FromSeconds(5));
        await Task.Delay(200);
        presence.Dispose();

        var journal = LireJournaux(env.Dossier);
        Assert.Contains("Presence mTLS ;", journal, StringComparison.Ordinal);
        Assert.DoesNotContain(env.CodeCabinet, journal, StringComparison.Ordinal);
        Assert.DoesNotContain("BEGIN", journal, StringComparison.Ordinal);
        var lignes = journal.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Count(l => l.Contains("Presence mTLS ;", StringComparison.Ordinal));
        Assert.InRange(lignes, 1, 3);
    }

    private static string LireJournaux(string racine)
    {
        var dossier = Path.Combine(racine, "journaux");
        if (!Directory.Exists(dossier))
        {
            return "";
        }

        return string.Join('\n', Directory.GetFiles(dossier).Select(LireFichierPartage));
    }

    private static string LireFichierPartage(string chemin)
    {
        using var flux = new FileStream(
            chemin,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        using var lecteur = new StreamReader(flux);
        return lecteur.ReadToEnd();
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
}
