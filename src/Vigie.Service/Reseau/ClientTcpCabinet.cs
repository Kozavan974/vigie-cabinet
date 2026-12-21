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

    public string? MotifRefus { get; private set; }

    /// <summary>
    /// Appairage SRP. <paramref name="certificatAutoriteConnu"/> sert au HMAC client
    /// (empreinte CA) avant <c>appairage.resultat</c>.
    /// </summary>
    public async Task<bool> AppairerAvecAutoriteAsync(
        string hote,
        int port,
        string codeCabinet,
        string nomPoste,
        X509Certificate2 certificatAutoriteConnu,
        CancellationToken annulation = default)
    {
        MotifRefus = null;
        using var tcp = new TcpClient();
        await tcp.ConnectAsync(hote, port, annulation).ConfigureAwait(false);
        await using var reseau = tcp.GetStream();
        await using var ssl = new SslStream(reseau, leaveInnerStreamOpen: false, (_, cert, _, _) => cert is not null);

        await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
        {
            TargetHost = hote,
            EnabledSslProtocols = LiaisonCanalTls.Protocoles,
            CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
        }, annulation).ConfigureAwait(false);

        var etat = EchangeSrp.CreerClient(codeCabinet);
        var clientMsg = EnveloppeCanal.Demande(
            TypesProtocole.AppairageClient,
            JsonSerializer.SerializeToElement(new Dictionary<string, object?>
            {
                ["identite"] = LimitesProtocole.IdentiteSrp,
                ["a"] = EchangeSrp.VersBase64(etat.A),
                ["nomPoste"] = nomPoste,
                ["nomWindows"] = Environment.MachineName,
                ["role"] = "posteCabinet",
            }));
        await FluxTrame.EcrireAsync(ssl, clientMsg, annulation).ConfigureAwait(false);

        var rejets = new CompteurRejetsLiaison();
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

        var sel = EchangeSrp.DepuisBase64(LireChaine(serveurMsg.Donnees, "sel"));
        var b = EchangeSrp.DepuisBase64(LireChaine(serveurMsg.Donnees, "b"));
        var m1 = EchangeSrp.CalculerM1Client(etat, sel, b);
        var csr = _magasinCles.CreerDemandePkcs10(_nomConteneurPoste, nomPoste);
        var liaison = LiaisonCanalTls.LireLiaisonPointDeTerminaison(ssl);
        var hmac = EchangeSrp.HmacClient(etat.CleSession!, liaison, certificatAutoriteConnu.RawData, csr);

        var preuve = EnveloppeCanal.Demande(
            TypesProtocole.AppairagePreuve,
            JsonSerializer.SerializeToElement(new Dictionary<string, object?>
            {
                ["m1"] = EchangeSrp.VersBase64(m1),
                ["hmac"] = EchangeSrp.VersBase64(hmac),
                ["demandeCertificat"] = Convert.ToBase64String(csr),
            }));
        await FluxTrame.EcrireAsync(ssl, preuve, annulation).ConfigureAwait(false);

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

        CertificatAutorite = X509CertificateLoader.LoadCertificate(certAutoriteDer);
        var publicPoste = X509CertificateLoader.LoadCertificate(certPosteDer);
        var cle = _magasinCles.OuvrirCle(_nomConteneurPoste);
        if (cle is null)
        {
            CertificatPoste = publicPoste;
            return true;
        }

        try
        {
            using var liee = publicPoste.CopyWithPrivateKey(cle);
            var pfx = liee.Export(X509ContentType.Pfx);
            CertificatPoste = X509CertificateLoader.LoadPkcs12(pfx, (string?)null);
        }
        finally
        {
            cle.Dispose();
        }

        return true;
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
