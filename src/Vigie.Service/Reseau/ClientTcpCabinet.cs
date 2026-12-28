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
/// Client TCP 47851 : appairage puis reconnexion TLS mutuel.
/// </summary>
public sealed class ClientTcpCabinet : IDisposable
{
    private readonly IMagasinClesEcdsa _magasinCles;
    private readonly string _nomConteneurPoste;

    public ClientTcpCabinet(IMagasinClesEcdsa magasinCles, string? nomConteneurPoste = null)
    {
        _magasinCles = magasinCles;
        _nomConteneurPoste = nomConteneurPoste ?? AutoriteCabinet.NomConteneurPoste;
    }

    public X509Certificate2? CertificatPoste { get; private set; }

    public X509Certificate2? CertificatAutorite { get; private set; }

    public void UtiliserCertificats(X509Certificate2 poste, X509Certificate2 autorite)
    {
        CertificatPoste = poste;
        CertificatAutorite = autorite;
    }

    public string? MotifRefus { get; private set; }

    public string DerniereEtape { get; private set; } = "";

    public string? DernierTypeErreur { get; private set; }

    /// <summary>
    /// Appairage SRP. L’autorité vient de la chaîne TLS ; un certificat connu
    /// n’est utilisé que par les essais déjà écrits.
    /// </summary>
    public Task<bool> AppairerAvecAutoriteAsync(
        string hote,
        int port,
        string codeCabinet,
        string nomPoste,
        X509Certificate2 certificatAutoriteConnu,
        CancellationToken annulation = default) =>
        AppairerAsync(hote, port, codeCabinet, nomPoste, "posteCabinet", certificatAutoriteConnu, annulation);

    public Task<bool> AppairerAsync(
        string hote,
        int port,
        string codeCabinet,
        string nomPoste,
        string role,
        CancellationToken annulation = default) =>
        AppairerAsync(hote, port, codeCabinet, nomPoste, role, certificatAutoriteConnu: null, annulation);

    private async Task<bool> AppairerAsync(
        string hote,
        int port,
        string codeCabinet,
        string nomPoste,
        string role,
        X509Certificate2? certificatAutoriteConnu,
        CancellationToken annulation)
    {
        MotifRefus = null;
        DerniereEtape = "connexion";
        DernierTypeErreur = null;
        using var tcp = new TcpClient();
        X509Certificate2? feuilleServeur = null;
        var certificatsChaine = new List<X509Certificate2>();
        X509Certificate2? autoriteTls = null;
        try
        {
        await tcp.ConnectAsync(hote, port, annulation).ConfigureAwait(false);
        await using var reseau = tcp.GetStream();
        await using var ssl = new SslStream(reseau, leaveInnerStreamOpen: false, (_, cert, chain, _) =>
        {
            if (cert is null)
            {
                return false;
            }

            feuilleServeur = cert as X509Certificate2
                ?? X509CertificateLoader.LoadCertificate(cert.GetRawCertData());
            if (chain is not null)
            {
                foreach (var element in chain.ChainElements)
                {
                    certificatsChaine.Add(new X509Certificate2(element.Certificate));
                }

                foreach (var extra in chain.ChainPolicy.ExtraStore)
                {
                    certificatsChaine.Add(new X509Certificate2(extra));
                }
            }

            return true;
        });

        DerniereEtape = "poigneeTls";
        await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
        {
            TargetHost = hote,
            EnabledSslProtocols = LiaisonCanalTls.Protocoles,
            CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
        }, annulation).ConfigureAwait(false);

        DerniereEtape = "autorite";
        if (feuilleServeur is null)
        {
            NoterRefusAutorite(feuilleServeur, certificatsChaine);
            MotifRefus = "autoriteRefusee";
            return false;
        }

        // Schannel omet souvent l'autorité auto-signée : la chaîne peut ne
        // contenir que la feuille. L'autorité connue reste exigée si elle existe.
        autoriteTls = ExtraireAutorite(feuilleServeur, certificatsChaine, certificatAutoriteConnu);
        if (autoriteTls is not null
            && !AutoriteUtilisable(feuilleServeur, autoriteTls, certificatAutoriteConnu))
        {
            NoterRefusAutorite(feuilleServeur, certificatsChaine);
            MotifRefus = "autoriteRefusee";
            return false;
        }

        DerniereEtape = "srpClient";
        var etat = EchangeSrp.CreerClient(codeCabinet);
        var roleEnvoye = role is "posteADistance" ? "posteADistance" : "posteCabinet";
        var clientMsg = EnveloppeCanal.Demande(
            TypesProtocole.AppairageClient,
            JsonSerializer.SerializeToElement(new Dictionary<string, object?>
            {
                ["identite"] = LimitesProtocole.IdentiteSrp,
                ["a"] = EchangeSrp.VersBase64(etat.A),
                ["nomPoste"] = nomPoste,
                ["nomWindows"] = Environment.MachineName,
                ["role"] = roleEnvoye,
            }));
        await FluxTrame.EcrireAsync(ssl, clientMsg, annulation).ConfigureAwait(false);

        var rejets = new CompteurRejetsLiaison();
        DerniereEtape = "srpServeur";
        var (issueServeur, serveurMsg) = await FluxTrame.LireMessageAsync(ssl, rejets, annulation).ConfigureAwait(false);
        if (issueServeur != IssueLectureTrame.Ok || serveurMsg is null)
        {
            MotifRefus = "preuveRefusee";
            return false;
        }

        if (serveurMsg.Type == TypesProtocole.AppairageRefus)
        {
            MotifRefus = LireChaine(serveurMsg.Donnees, "motif") ?? "fenetreFermee";
            return false;
        }

        if (serveurMsg.Type != TypesProtocole.AppairageServeur)
        {
            MotifRefus = "preuveRefusee";
            return false;
        }

        DerniereEtape = "autorite";
        if (!CompleterAutoriteDepuisServeur(
                ref autoriteTls,
                serveurMsg.Donnees,
                feuilleServeur,
                certificatAutoriteConnu,
                ssl,
                certificatsChaine))
        {
            return false;
        }

        var sel = EchangeSrp.DepuisBase64(LireChaine(serveurMsg.Donnees, "sel"));
        var b = EchangeSrp.DepuisBase64(LireChaine(serveurMsg.Donnees, "b"));
        DerniereEtape = "preuve";
        var m1 = EchangeSrp.CalculerM1Client(etat, sel, b);
        var csr = _magasinCles.CreerDemandePkcs10(_nomConteneurPoste, nomPoste);
        var liaison = LiaisonCanalTls.LireLiaisonPointDeTerminaison(ssl);
        var hmac = EchangeSrp.HmacClient(etat.CleSession!, liaison, autoriteTls!.RawData, csr);

        var preuve = EnveloppeCanal.Demande(
            TypesProtocole.AppairagePreuve,
            JsonSerializer.SerializeToElement(new Dictionary<string, object?>
            {
                ["m1"] = EchangeSrp.VersBase64(m1),
                ["hmac"] = EchangeSrp.VersBase64(hmac),
                ["demandeCertificat"] = Convert.ToBase64String(csr),
            }));
        await FluxTrame.EcrireAsync(ssl, preuve, annulation).ConfigureAwait(false);

        DerniereEtape = "resultat";
        var (issueResultat, resultat) = await FluxTrame.LireMessageAsync(ssl, rejets, annulation).ConfigureAwait(false);
        if (issueResultat != IssueLectureTrame.Ok || resultat is null)
        {
            MotifRefus = "preuveRefusee";
            return false;
        }

        if (resultat.Type == TypesProtocole.AppairageRefus)
        {
            MotifRefus = LireChaine(resultat.Donnees, "motif") ?? "preuveRefusee";
            return false;
        }

        if (resultat.Type != TypesProtocole.AppairageResultat)
        {
            MotifRefus = "preuveRefusee";
            return false;
        }

        var m2 = EchangeSrp.DepuisBase64(LireChaine(resultat.Donnees, "m2"));
        if (!EchangeSrp.VerifierM2(etat, m1, m2))
        {
            MotifRefus = "preuveRefusee";
            return false;
        }

        var hmacServeur = EchangeSrp.DepuisBase64(LireChaine(resultat.Donnees, "hmac"));
        var certPosteDer = Convert.FromBase64String(LireChaine(resultat.Donnees, "certificatPoste")!);
        var certAutoriteDer = Convert.FromBase64String(LireChaine(resultat.Donnees, "certificatAutorite")!);
        var hmacAttendu = EchangeSrp.HmacServeur(etat.CleSession!, liaison, certAutoriteDer, certPosteDer);
        if (!EchangeSrp.HmacEgaux(hmacAttendu, hmacServeur))
        {
            MotifRefus = "preuveRefusee";
            return false;
        }

        if (autoriteTls is null
            || !autoriteTls.RawData.AsSpan().SequenceEqual(certAutoriteDer)
            || !ValidationCertificatCabinet.EstEmisParOuEstAutorite(feuilleServeur, autoriteTls))
        {
            MotifRefus = "preuveRefusee";
            return false;
        }

        CertificatAutorite = X509CertificateLoader.LoadCertificate(certAutoriteDer);
        AssocierCertificatPoste(certPosteDer);
        return CertificatPoste is not null;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (AuthenticationException)
        {
            DernierTypeErreur = "AuthenticationException";
            MotifRefus = "tlsRefuse";
            return false;
        }
        catch (Exception ex)
        {
            DernierTypeErreur = ex.GetType().Name;
            MotifRefus = ExceptionReseau.EstErreurReseau(ex) ? "reseau" : "technique";
            return false;
        }
        finally
        {
            autoriteTls?.Dispose();
            feuilleServeur?.Dispose();
            foreach (var cert in certificatsChaine)
            {
                cert.Dispose();
            }
        }
    }

    private void AssocierCertificatPoste(byte[] certPosteDer)
    {
        var publicPoste = X509CertificateLoader.LoadCertificate(certPosteDer);
        using var cle = _magasinCles.OuvrirCle(_nomConteneurPoste);
        if (cle is null)
        {
            CertificatPoste = publicPoste;
            return;
        }

        try
        {
            using var liee = publicPoste.CopyWithPrivateKey(cle);
            // Essais (clé exportable) : PFX en mémoire seulement, jamais sur le disque.
            var pfx = liee.Export(X509ContentType.Pfx);
            CertificatPoste = X509CertificateLoader.LoadPkcs12(pfx, (string?)null);
            publicPoste.Dispose();
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            publicPoste.Dispose();
            var publicRelu = X509CertificateLoader.LoadCertificate(certPosteDer);
            var cleRelue = _magasinCles.OuvrirCle(_nomConteneurPoste);
            if (cleRelue is null)
            {
                CertificatPoste = publicRelu;
                return;
            }

            CertificatPoste = publicRelu.CopyWithPrivateKey(cleRelue);
        }
    }

    /// <summary>
    /// Persiste uniquement les certificats publics ; la clé privée reste dans le CNG.
    /// </summary>
    public void EnregistrerCertificats(string dossierAutorite)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dossierAutorite);
        if (CertificatPoste is null || CertificatAutorite is null)
        {
            return;
        }

        Directory.CreateDirectory(dossierAutorite);
        // Jamais de .pfx : clé privée non exportable dans le magasin CNG (stockage.md Décidé).
        File.WriteAllBytes(
            Path.Combine(dossierAutorite, AutoriteCabinet.NomFichierCertificatPoste),
            CertificatPoste.Export(X509ContentType.Cert));
        File.WriteAllBytes(
            Path.Combine(dossierAutorite, "autorite.cer"),
            CertificatAutorite.Export(X509ContentType.Cert));
    }

    /// <summary>
    /// Recharge le certificat public du poste et l’associe à la clé CNG non exportable.
    /// </summary>
    public static X509Certificate2? ChargerCertificatPoste(
        string dossierAutorite,
        IMagasinClesEcdsa magasinCles,
        string nomConteneurPoste = AutoriteCabinet.NomConteneurPoste)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dossierAutorite);
        ArgumentNullException.ThrowIfNull(magasinCles);
        var chemin = Path.Combine(dossierAutorite, AutoriteCabinet.NomFichierCertificatPoste);
        if (!File.Exists(chemin))
        {
            return null;
        }

        var octets = File.ReadAllBytes(chemin);
        using var publicSeul = X509CertificateLoader.LoadCertificate(octets);
        using var cle = magasinCles.OuvrirCle(nomConteneurPoste);
        if (cle is null)
        {
            return null;
        }

        using var liee = publicSeul.CopyWithPrivateKey(cle);
        try
        {
            // Essais (clé exportable) : PFX en mémoire pour Schannel.
            var pfx = liee.Export(X509ContentType.Pfx);
            return X509CertificateLoader.LoadPkcs12(pfx, (string?)null);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            // Production : clé CNG non exportable — association directe.
            var publicRelu = X509CertificateLoader.LoadCertificate(octets);
            var cleRelue = magasinCles.OuvrirCle(nomConteneurPoste);
            if (cleRelue is null)
            {
                publicRelu.Dispose();
                return null;
            }

            return publicRelu.CopyWithPrivateKey(cleRelue);
        }
    }

    public async Task<bool> ConnecterMutuelAsync(
        string hote,
        int port,
        int versionProtocole = LimitesProtocole.VersionCourante,
        string? nomPoste = null,
        string? role = null,
        CancellationToken annulation = default)
    {
        if (CertificatPoste is null || CertificatAutorite is null)
        {
            return false;
        }

        try
        {
            using var tcp = new TcpClient();
            await tcp.ConnectAsync(hote, port, annulation).ConfigureAwait(false);
            await using var reseau = tcp.GetStream();
            var autorite = CertificatAutorite;
            await using var ssl = new SslStream(reseau, leaveInnerStreamOpen: false, (_, cert, chain, errors) =>
                ValidationCertificatCabinet.Valider(cert, chain, errors, autorite, revocation: null));

            var clientCerts = new X509CertificateCollection { CertificatPoste };
            await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
            {
                TargetHost = hote,
                ClientCertificates = clientCerts,
                EnabledSslProtocols = LiaisonCanalTls.Protocoles,
                CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
                LocalCertificateSelectionCallback = (_, _, locaux, _, _) =>
                    locaux.Count > 0 ? locaux[0] : CertificatPoste,
            }, annulation).ConfigureAwait(false);

            if (ssl.RemoteCertificate is null)
            {
                MotifRefus = "sans_certificat_serveur";
                return false;
            }

            if (!ssl.IsMutuallyAuthenticated)
            {
                MotifRefus = "pas_mutuel";
                return false;
            }

            var ouverture = new EnveloppeCanal
            {
                V = versionProtocole,
                Type = TypesProtocole.Ouverture,
                Id = Guid.NewGuid().ToString("D"),
                ReponseA = null,
                Donnees = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
                {
                    ["versionProtocole"] = versionProtocole,
                    ["versionVigie"] = VersionVigie.Courante,
                    ["nomPoste"] = nomPoste ?? Environment.MachineName,
                    ["nomWindows"] = Environment.MachineName,
                    ["role"] = role is "posteADistance" ? "posteADistance" : "posteCabinet",
                }),
            };
            await FluxTrame.EcrireAsync(ssl, ouverture, annulation).ConfigureAwait(false);

            var rejets = new CompteurRejetsLiaison();
            var (issue, reponse) = await FluxTrame.LireMessageAsync(ssl, rejets, annulation).ConfigureAwait(false);
            if (issue != IssueLectureTrame.Ok || reponse is null)
            {
                MotifRefus = "ouverture_sans_reponse";
                return false;
            }

            if (reponse.Type == TypesProtocole.RefusVersion)
            {
                MotifRefus = "refus.version";
                return false;
            }

            if (reponse.Type != TypesProtocole.OuvertureReponse)
            {
                MotifRefus = "type:" + reponse.Type;
                return false;
            }

            return true;
        }
        catch (Exception) when (annulation.IsCancellationRequested)
        {
            throw;
        }
        catch (AuthenticationException)
        {
            MotifRefus = "tls_refuse";
            return false;
        }
        catch (IOException)
        {
            // Schannel : certificat client révoqué / refusé → fermeture brutale.
            MotifRefus = "tls_refuse";
            return false;
        }
    }

    /// <summary>
    /// Annonce le départ au serveur (meilleur effort, TLS mutuel).
    /// </summary>
    public async Task<bool> SignalerDepartAsync(
        string hote,
        int port,
        string? nomPoste = null,
        string? role = null,
        CancellationToken annulation = default)
    {
        if (!await ConnecterMutuelAsync(hote, port, nomPoste: nomPoste, role: role, annulation: annulation)
                .ConfigureAwait(false))
        {
            return false;
        }

        try
        {
            using var tcp = new TcpClient();
            await tcp.ConnectAsync(hote, port, annulation).ConfigureAwait(false);
            await using var reseau = tcp.GetStream();
            var autorite = CertificatAutorite!;
            await using var ssl = new SslStream(reseau, leaveInnerStreamOpen: false, (_, cert, chain, errors) =>
                ValidationCertificatCabinet.Valider(cert, chain, errors, autorite, revocation: null));
            var clientCerts = new X509CertificateCollection { CertificatPoste! };
            await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
            {
                TargetHost = hote,
                ClientCertificates = clientCerts,
                EnabledSslProtocols = LiaisonCanalTls.Protocoles,
                CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
            }, annulation).ConfigureAwait(false);

            var ouverture = EnveloppeCanal.Demande(
                TypesProtocole.Ouverture,
                JsonSerializer.SerializeToElement(new Dictionary<string, object?>
                {
                    ["versionProtocole"] = LimitesProtocole.VersionCourante,
                    ["versionVigie"] = VersionVigie.Courante,
                    ["nomPoste"] = nomPoste ?? Environment.MachineName,
                    ["nomWindows"] = Environment.MachineName,
                    ["role"] = role is "posteADistance" ? "posteADistance" : "posteCabinet",
                }));
            await FluxTrame.EcrireAsync(ssl, ouverture, annulation).ConfigureAwait(false);
            var rejets = new CompteurRejetsLiaison();
            var (issue, reponse) = await FluxTrame.LireMessageAsync(ssl, rejets, annulation).ConfigureAwait(false);
            if (issue != IssueLectureTrame.Ok || reponse is null || reponse.Type != TypesProtocole.OuvertureReponse)
            {
                return false;
            }

            var depart = EnveloppeCanal.Demande(TypesProtocole.Depart, JsonSerializer.SerializeToElement(new Dictionary<string, object?>()));
            await FluxTrame.EcrireAsync(ssl, depart, annulation).ConfigureAwait(false);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    internal static X509Certificate2? ExtraireAutorite(
        X509Certificate2? feuille,
        List<X509Certificate2> chaine,
        X509Certificate2? connue)
    {
        if (feuille is null)
        {
            return connue is null ? null : new X509Certificate2(connue);
        }

        foreach (var candidat in chaine)
        {
            if (candidat.RawData.AsSpan().SequenceEqual(feuille.RawData))
            {
                continue;
            }

            if (ValidationCertificatCabinet.EstEmisParOuEstAutorite(feuille, candidat))
            {
                return new X509Certificate2(candidat);
            }
        }

        if (connue is not null && ValidationCertificatCabinet.EstEmisParOuEstAutorite(feuille, connue))
        {
            return new X509Certificate2(connue);
        }

        return null;
    }

    internal static string DetailAutoriteRefusee(
        X509Certificate2? feuille,
        IReadOnlyCollection<X509Certificate2> chaine)
    {
        var feuillePresente = feuille is not null ? "oui" : "non";
        var emetteurEgalSujet = feuille is not null
            && string.Equals(feuille.Issuer, feuille.Subject, StringComparison.Ordinal)
            ? "oui"
            : "non";
        return "chaine=" + chaine.Count
            + ";feuille=" + feuillePresente
            + ";emetteurEgalSujet=" + emetteurEgalSujet;
    }

    private bool CompleterAutoriteDepuisServeur(
        ref X509Certificate2? autoriteTls,
        JsonElement donnees,
        X509Certificate2 feuilleServeur,
        X509Certificate2? certificatAutoriteConnu,
        SslStream ssl,
        List<X509Certificate2> certificatsChaine)
    {
        _ = LiaisonCanalTls.LireLiaisonPointDeTerminaison(ssl);
        var transmise = LireChaine(donnees, "certificatAutorite");
        if (autoriteTls is not null)
        {
            if (string.IsNullOrWhiteSpace(transmise))
            {
                return true;
            }

            var recue = LireAutoriteTransmise(transmise);
            if (recue is null
                || !autoriteTls.RawData.AsSpan().SequenceEqual(recue.RawData)
                || !AutoriteUtilisable(feuilleServeur, recue, certificatAutoriteConnu))
            {
                recue?.Dispose();
                NoterRefusAutorite(feuilleServeur, certificatsChaine);
                MotifRefus = "autoriteRefusee";
                return false;
            }

            recue.Dispose();
            return true;
        }

        autoriteTls = LireAutoriteTransmise(transmise);
        if (autoriteTls is null
            || !AutoriteUtilisable(feuilleServeur, autoriteTls, certificatAutoriteConnu))
        {
            NoterRefusAutorite(feuilleServeur, certificatsChaine);
            MotifRefus = "autoriteRefusee";
            return false;
        }

        return true;
    }

    private static X509Certificate2? LireAutoriteTransmise(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte) || texte.Length > 8192)
        {
            return null;
        }

        try
        {
            var der = Convert.FromBase64String(texte);
            if (der.Length == 0 || der.Length > 4096)
            {
                return null;
            }

            return X509CertificateLoader.LoadCertificate(der);
        }
        catch (FormatException)
        {
            return null;
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return null;
        }
    }

    private static bool AutoriteUtilisable(
        X509Certificate2 feuille,
        X509Certificate2 autorite,
        X509Certificate2? connue)
    {
        if (connue is not null
            && !connue.RawData.AsSpan().SequenceEqual(autorite.RawData))
        {
            return false;
        }

        var maintenant = DateTime.UtcNow;
        if (feuille.NotBefore.ToUniversalTime() > maintenant
            || feuille.NotAfter.ToUniversalTime() < maintenant
            || autorite.NotBefore.ToUniversalTime() > maintenant
            || autorite.NotAfter.ToUniversalTime() < maintenant)
        {
            return false;
        }

        return ValidationCertificatCabinet.EstEmisParOuEstAutorite(feuille, autorite);
    }

    private void NoterRefusAutorite(
        X509Certificate2? feuille,
        IReadOnlyCollection<X509Certificate2> chaine) =>
        DernierTypeErreur = DetailAutoriteRefusee(feuille, chaine);

    public void Dispose()
    {
        CertificatPoste?.Dispose();
        CertificatAutorite?.Dispose();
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
