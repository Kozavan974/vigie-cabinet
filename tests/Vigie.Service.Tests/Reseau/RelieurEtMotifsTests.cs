using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Vigie.Service.Installation;
using Vigie.Service.Reseau;
using Vigie.Service.Tests.Installation;

namespace Vigie.Service.Tests.Reseau;

[Collection("ReseauEssai")]
public sealed class RelieurEtMotifsTests
{
    [Fact]
    public void Scan_pfx_trouve_fichier_cache_et_ignore_sous_dossier_inaccessible()
    {
        using var dossier = new DossierEssai();
        var lisible = Path.Combine(dossier.Racine, "autorite");
        Directory.CreateDirectory(lisible);
        var cache = Path.Combine(lisible, "poste.pfx");
        File.WriteAllText(cache, "essai");
        File.SetAttributes(cache, FileAttributes.Hidden | FileAttributes.System);

        var interdit = Path.Combine(dossier.Racine, "secrets");
        Directory.CreateDirectory(interdit);
        var aclPosee = EssayerInterdire(interdit);
        try
        {
            Assert.True(EnumerationDossierVigie.ContientFichierPfx(dossier.Racine));
        }
        finally
        {
            if (aclPosee)
            {
                RestaurerAcces(interdit);
            }
        }
    }

    [Fact]
    public async Task Relieur_detecte_pfx_cache_apres_appairage_sans_planter_sur_secrets()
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

        var pfx = Path.Combine(dossier.Racine, "autorite", "interdit.pfx");
        File.WriteAllText(pfx, "essai");
        File.SetAttributes(pfx, FileAttributes.Hidden);

        var secrets = Path.Combine(dossier.Racine, "secrets");
        new GestionnaireAclWindows().AppliquerSecrets(secrets);

        using var clientCles = new MagasinClesEssai(exportable: false);
        var relieur = new RelieurCabinet(clientCles, new ServiceMemoire());
        var (ok, motif) = await relieur.RelierAsync(
            dossier.Racine,
            "127.0.0.1",
            env.CodeCabinet,
            "Accueil",
            "posteCabinet",
            port: serveur.PortLocal);
        Assert.False(ok);
        Assert.Equal("pfxInterdit", motif);
        Assert.False(MagasinVigie.Ouvrir(dossier.Racine).Etat.Appairage.Relie);
    }

    [Fact]
    public async Task Relieur_reussit_meme_si_secrets_sont_reserves_au_systeme()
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
        new GestionnaireAclWindows().AppliquerSecrets(secrets);

        using var clientCles = new MagasinClesEssai(exportable: false);
        var relieur = new RelieurCabinet(clientCles, new ServiceMemoire());
        var (ok, motif) = await relieur.RelierAsync(
            dossier.Racine,
            "127.0.0.1",
            env.CodeCabinet,
            "Accueil",
            "posteCabinet",
            port: serveur.PortLocal);
        Assert.True(ok, motif);
        Assert.True(MagasinVigie.Ouvrir(dossier.Racine).Etat.Appairage.Relie);
    }

    [Fact]
    public async Task Relieur_ne_journalise_pas_ok_si_ecriture_etat_echoue()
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

        var cheminEtat = Path.Combine(dossier.Racine, "etat.json");
        File.SetAttributes(cheminEtat, FileAttributes.ReadOnly);
        try
        {
            using var clientCles = new MagasinClesEssai(exportable: false);
            var relieur = new RelieurCabinet(clientCles, new ServiceMemoire());
            var (ok, motif) = await relieur.RelierAsync(
                dossier.Racine,
                "127.0.0.1",
                env.CodeCabinet,
                "Accueil",
                "posteCabinet",
                port: serveur.PortLocal);
            Assert.False(ok);
            Assert.Equal("enregistrement", motif);
            Assert.False(MagasinVigie.Ouvrir(dossier.Racine).Etat.Appairage.Relie);
            var journaux = Directory.GetFiles(Path.Combine(dossier.Racine, "journaux"), "*.log");
            var texte = journaux.Length == 0
                ? ""
                : string.Join(Environment.NewLine, journaux.Select(File.ReadAllText));
            Assert.DoesNotContain("Appairage client ; resultat ; ok.", texte, StringComparison.Ordinal);
            Assert.Contains("Appairage client ; enregistrement ;", texte, StringComparison.Ordinal);
        }
        finally
        {
            File.SetAttributes(cheminEtat, FileAttributes.Normal);
        }
    }

    [Fact]
    public async Task Relieur_enregistre_empreintes_nom_serveur_et_identifiant()
    {
        using var env = new EnvironnementReseauEssai(clesExportables: false);
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        using var dossier = new DossierEssai();
        Directory.CreateDirectory(Path.Combine(dossier.Racine, "autorite"));
        var magasinClient = MagasinVigie.Ouvrir(dossier.Racine);
        magasinClient.Etat.Role = "posteCabinet";
        magasinClient.Etat.Cabinet.NomCabinet = "Cabinet Terra";
        magasinClient.EcrireEtat(magasinClient.Etat);

        using var clientCles = new MagasinClesEssai(exportable: false);
        var relieur = new RelieurCabinet(clientCles, new ServiceMemoire());
        var (ok, motif) = await relieur.RelierAsync(
            dossier.Racine,
            "127.0.0.1",
            env.CodeCabinet,
            "Accueil",
            "posteCabinet",
            port: serveur.PortLocal,
            nomWindowsServeur: "SERVEUR-LABO");
        Assert.True(ok, motif);
        var etat = MagasinVigie.Ouvrir(dossier.Racine).Etat;
        Assert.True(etat.Appairage.Relie);
        Assert.Equal("SERVEUR-LABO", etat.Appairage.NomWindowsServeur);
        Assert.False(string.IsNullOrWhiteSpace(etat.Appairage.EmpreinteAutorite));
        Assert.False(string.IsNullOrWhiteSpace(etat.Appairage.EmpreinteCertificatPoste));
        Assert.NotNull(etat.Appairage.FinCertificatPoste);
        Assert.Equal(
            Vigie.Core.IdentifiantCabinet.Calculer("Cabinet Terra", etat.Appairage.EmpreinteAutorite!),
            etat.Cabinet.IdentifiantCabinet);
    }

    [Fact]
    public async Task Relieur_laisse_remonter_operation_annulee()
    {
        using var dossier = new DossierEssai();
        using var clientCles = new MagasinClesEssai();
        var relieur = new RelieurCabinet(clientCles, new ServiceMemoire());
        using var annulation = new CancellationTokenSource();
        annulation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            relieur.RelierAsync(
                dossier.Racine,
                "127.0.0.1",
                "AB-1234",
                "Accueil",
                "posteCabinet",
                annulation.Token,
                port: 1));
    }

    [Fact]
    public async Task Relieur_retourne_enregistrement_si_ouverture_locale_impossible()
    {
        using var env = new EnvironnementReseauEssai(clesExportables: false);
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        var fichier = Path.GetTempFileName();
        try
        {
            using var clientCles = new MagasinClesEssai(exportable: false);
            var relieur = new RelieurCabinet(clientCles, new ServiceMemoire());
            var (ok, motif) = await relieur.RelierAsync(
                fichier,
                "127.0.0.1",
                env.CodeCabinet,
                "Accueil",
                "posteCabinet",
                port: serveur.PortLocal);
            Assert.False(ok);
            Assert.Equal("enregistrement", motif);
            Assert.NotEqual("reseau", motif);
            Assert.NotEqual("preuveRefusee", motif);
        }
        finally
        {
            File.Delete(fichier);
        }
    }

    [Fact]
    public async Task Client_port_ferme_reste_motif_reseau_sans_secret()
    {
        using var clientCles = new MagasinClesEssai();
        using var client = new ClientTcpCabinet(clientCles);
        var ok = await client.AppairerAsync("127.0.0.1", 1, "AB-1234", "Accueil", "posteCabinet");
        Assert.False(ok);
        Assert.Equal("reseau", client.MotifRefus);
        Assert.False(string.IsNullOrWhiteSpace(client.DernierTypeErreur));
        Assert.DoesNotContain("AB-1234", client.DernierTypeErreur, StringComparison.Ordinal);
        Assert.DoesNotContain("AB-1234", client.MotifRefus, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Client_erreur_cryptographique_devient_motif_technique()
    {
        using var env = new EnvironnementReseauEssai();
        env.Fenetre.OuvrirAjoutPoste();
        using var serveur = new ServeurTcpCabinet(env.Options);
        serveur.Demarrer();

        using var interne = new MagasinClesEssai();
        using var clientCles = new MagasinClesQuiEchoue(interne);
        using var client = new ClientTcpCabinet(clientCles);
        var ok = await client.AppairerAvecAutoriteAsync(
            "127.0.0.1",
            serveur.PortLocal,
            env.CodeCabinet,
            "Accueil",
            env.Autorite.ChargerAutorite());
        Assert.False(ok);
        Assert.Equal("technique", client.MotifRefus);
        Assert.Equal("preuve", client.DerniereEtape);
        Assert.Equal("CryptographicException", client.DernierTypeErreur);
        Assert.DoesNotContain(env.CodeCabinet, client.DernierTypeErreur, StringComparison.Ordinal);
    }

    [Fact]
    public void Serveur_limite_les_journaux_io_par_etape()
    {
        using var env = new EnvironnementReseauEssai();
        var journal = new List<string>();
        var options = new OptionsReseauCabinet
        {
            Magasin = env.Magasin,
            Autorite = env.Autorite,
            Fenetre = env.Fenetre,
            PareFeu = env.PareFeu,
            MagasinCles = env.MagasinCles,
            PortTcp = 0,
            PortUdp = 0,
            Noter = journal.Add,
        };
        using var serveur = new ServeurTcpCabinet(options);
        serveur.NoterIoInterrompue("poigneeTls");
        serveur.NoterIoInterrompue("poigneeTls");
        serveur.NoterIoInterrompue("sessionAppairage");
        serveur.NoterIoInterrompue("sessionAppairage");

        Assert.Equal(2, journal.Count);
        Assert.Contains(journal, l => l.Contains("poigneeTls", StringComparison.Ordinal));
        Assert.Contains(journal, l => l.Contains("sessionAppairage", StringComparison.Ordinal));
        Assert.DoesNotContain(journal, l => l.Contains(env.CodeCabinet, StringComparison.Ordinal));
    }

    private static bool EssayerInterdire(string dossier)
    {
        try
        {
            using var identiteWindows = WindowsIdentity.GetCurrent();
            var identite = identiteWindows.User;
            if (identite is null)
            {
                return false;
            }

            var info = new DirectoryInfo(dossier);
            var securite = info.GetAccessControl();
            securite.AddAccessRule(new FileSystemAccessRule(
                identite,
                FileSystemRights.ListDirectory | FileSystemRights.ReadData,
                AccessControlType.Deny));
            info.SetAccessControl(securite);
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or InvalidOperationException or PlatformNotSupportedException)
        {
            return false;
        }
    }

    private static void RestaurerAcces(string dossier)
    {
        using var identiteWindows = WindowsIdentity.GetCurrent();
        var identite = identiteWindows.User;
        if (identite is null)
        {
            return;
        }

        var info = new DirectoryInfo(dossier);
        var securite = info.GetAccessControl();
        securite.PurgeAccessRules(identite);
        info.SetAccessControl(securite);
    }

    private sealed class MagasinClesQuiEchoue : IMagasinClesEcdsa
    {
        private readonly MagasinClesEssai _interne;

        public MagasinClesQuiEchoue(MagasinClesEssai interne) => _interne = interne;

        public ECDsa CreerCle(string nomConteneur) => _interne.CreerCle(nomConteneur);

        public ECDsa? OuvrirCle(string nomConteneur) => _interne.OuvrirCle(nomConteneur);

        public void SupprimerCle(string nomConteneur) => _interne.SupprimerCle(nomConteneur);

        public X509Certificate2 CreerCertificatAutoSigne(
            string nomConteneur,
            string sujet,
            DateTimeOffset pasAvant,
            DateTimeOffset pasApres) =>
            _interne.CreerCertificatAutoSigne(nomConteneur, sujet, pasAvant, pasApres);

        public X509Certificate2 EmmettreDepuisDemande(
            string nomConteneurAutorite,
            X509Certificate2 autorite,
            byte[] demandePkcs10Der,
            string sujet,
            DateTimeOffset pasAvant,
            DateTimeOffset pasApres) =>
            _interne.EmmettreDepuisDemande(
                nomConteneurAutorite,
                autorite,
                demandePkcs10Der,
                sujet,
                pasAvant,
                pasApres);

        public byte[] CreerDemandePkcs10(string nomConteneur, string sujet) =>
            throw new CryptographicException("essai");

        public void Dispose() => _interne.Dispose();
    }
}
