using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Vigie.Core.Protocole;
using Vigie.Core.Stockage;

namespace Vigie.Core.Securite;

/// <summary>
/// Autorité du cabinet : création, émission, renouvellement. Clés via <see cref="IMagasinClesEcdsa"/>.
/// </summary>
public sealed class AutoriteCabinet
{
    public const string NomConteneurAutorite = "Vigie-Autorite-Cabinet";

    public const string NomConteneurServeur = "Vigie-Cert-Serveur";

    /// <summary>Conteneur CNG du certificat de poste (client) : clé non exportable.</summary>
    public const string NomConteneurPoste = "Vigie-Cert-Poste";

    public const string NomFichierCertificatPoste = "poste.cer";

    private readonly string _dossier;
    private readonly IMagasinClesEcdsa _magasin;
    private readonly TimeProvider _horloge;
    private readonly ListeRevocation _revocation;

    public AutoriteCabinet(string dossierAutorite, IMagasinClesEcdsa magasin, TimeProvider? horloge = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dossierAutorite);
        ArgumentNullException.ThrowIfNull(magasin);
        Directory.CreateDirectory(dossierAutorite);
        _dossier = dossierAutorite;
        _magasin = magasin;
        _horloge = horloge ?? TimeProvider.System;
        _revocation = new ListeRevocation(dossierAutorite);
    }

    public ListeRevocation Revocation => _revocation;

    public string CheminCertificatAutorite => Path.Combine(_dossier, "autorite.cer");

    public string CheminCertificatServeur => Path.Combine(_dossier, "serveur.cer");

    public bool Existe => File.Exists(CheminCertificatAutorite) && File.Exists(CheminCertificatServeur);

    public X509Certificate2 ChargerAutorite() =>
        X509CertificateLoader.LoadCertificate(File.ReadAllBytes(CheminCertificatAutorite));

    public X509Certificate2 ChargerServeur()
    {
        var octets = File.ReadAllBytes(CheminCertificatServeur);
        var publicSeul = X509CertificateLoader.LoadCertificate(octets);
        var avecCle = _magasin.OuvrirCle(NomConteneurServeur);
        if (avecCle is null)
        {
            return publicSeul;
        }

        try
        {
            try
            {
                using var liee = publicSeul.CopyWithPrivateKey(avecCle);
                // Essais (clé exportable) : PFX en mémoire pour Schannel.
                var pfx = liee.Export(X509ContentType.Pfx);
                return X509CertificateLoader.LoadPkcs12(pfx, (string?)null);
            }
            catch (CryptographicException)
            {
                // Production : clé CNG non exportable — association directe, comme le client.
            }

            var publicRelu = X509CertificateLoader.LoadCertificate(octets);
            var cleRelue = _magasin.OuvrirCle(NomConteneurServeur);
            if (cleRelue is null)
            {
                return publicRelu;
            }

            return publicRelu.CopyWithPrivateKey(cleRelue);
        }
        finally
        {
            avecCle.Dispose();
        }
    }

    public string EmpreinteAutorite() => EmpreinteCertificat.Sha256Hex(ChargerAutorite());

    public ResultatCreationAutorite Creer(string nomCabinet, MagasinVigie magasin)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nomCabinet);
        ArgumentNullException.ThrowIfNull(magasin);

        var maintenant = _horloge.GetUtcNow();
        var fin = maintenant.AddYears(LimitesProtocole.ValiditeCertificatAnnees);
        var autorite = _magasin.CreerCertificatAutoSigne(NomConteneurAutorite, $"Vigie CA {nomCabinet}", maintenant, fin);
        File.WriteAllBytes(CheminCertificatAutorite, autorite.Export(X509ContentType.Cert));

        var demandeServeur = _magasin.CreerDemandePkcs10(NomConteneurServeur, Environment.MachineName);
        var certServeur = _magasin.EmmettreDepuisDemande(
            NomConteneurAutorite,
            autorite,
            demandeServeur,
            Environment.MachineName,
            maintenant,
            fin);
        File.WriteAllBytes(CheminCertificatServeur, certServeur.Export(X509ContentType.Cert));

        var code = GenerateurCodeCabinet.Generer();
        var sel = EchangeSrp.GenererSel();
        var verificateur = EchangeSrp.GenererVerificateur(code, sel);
        var blobSrp = Concatener(sel, verificateur);
        if (!magasin.Secrets.Enregistrer(LimitesProtocole.ReferenceVerificateurSrp, LimitesProtocole.UsageVerificateurSrp, blobSrp)
            || !magasin.Secrets.Enregistrer(LimitesProtocole.ReferenceCodeCabinet, LimitesProtocole.UsageCodeCabinet, Encoding.UTF8.GetBytes(code)))
        {
            return new ResultatCreationAutorite(false, "", EmpreinteCertificat.Sha256Hex(autorite));
        }

        if (!magasin.MettreAJourEtat(courant =>
            {
                courant.Cabinet.NomCabinet = nomCabinet.Trim();
                courant.Role = "serveur";
                courant.RoleDetecte = "serveur";
                courant.Secrets.VerificateurSrp = new SecretPresent { Present = true, Reference = LimitesProtocole.ReferenceVerificateurSrp };
                courant.Secrets.CodeCabinet = new SecretPresent { Present = true, Reference = LimitesProtocole.ReferenceCodeCabinet };
                courant.Appairage.Relie = true;
                courant.Appairage.EmpreinteAutorite = EmpreinteCertificat.Sha256Hex(autorite);
                courant.Appairage.EmpreinteCertificatPoste = EmpreinteCertificat.Sha256Hex(certServeur);
                courant.Appairage.FinCertificatPoste = fin;
                courant.Appairage.NomWindowsServeur = Environment.MachineName;
            }))
        {
            return new ResultatCreationAutorite(false, "", EmpreinteCertificat.Sha256Hex(autorite));
        }

        return new ResultatCreationAutorite(true, code, EmpreinteCertificat.Sha256Hex(autorite));
    }

    public X509Certificate2 EmmettrePoste(byte[] demandePkcs10, string nomPoste)
    {
        var autorite = ChargerAutorite();
        var maintenant = _horloge.GetUtcNow();
        var fin = maintenant.AddYears(LimitesProtocole.ValiditeCertificatAnnees);
        var cert = _magasin.EmmettreDepuisDemande(
            NomConteneurAutorite,
            autorite,
            demandePkcs10,
            nomPoste,
            maintenant,
            fin);
        var chemin = Path.Combine(_dossier, $"poste-{CheminsStockage.AssainirNom(nomPoste)}.cer");
        File.WriteAllBytes(chemin, cert.Export(X509ContentType.Cert));
        return cert;
    }

    public bool AccepteRenouvellement(DateTimeOffset finCertificat)
    {
        var maintenant = _horloge.GetUtcNow();
        return finCertificat - maintenant <= TimeSpan.FromDays(LimitesProtocole.RenouvellementJoursAvant)
            && finCertificat > maintenant;
    }

    public static bool EssayerLireVerificateur(CoffreSecrets coffre, out byte[] sel, out byte[] verificateur)
    {
        sel = [];
        verificateur = [];
        var blob = coffre.Lire(LimitesProtocole.ReferenceVerificateurSrp, LimitesProtocole.UsageVerificateurSrp);
        if (blob is null || blob.Length < 20)
        {
            return false;
        }

        sel = blob.AsSpan(0, 16).ToArray();
        verificateur = blob.AsSpan(16).ToArray();
        return true;
    }

    private static byte[] Concatener(byte[] sel, byte[] verificateur)
    {
        var blob = new byte[sel.Length + verificateur.Length];
        sel.CopyTo(blob, 0);
        verificateur.CopyTo(blob, sel.Length);
        return blob;
    }
}

public readonly record struct ResultatCreationAutorite(bool Ok, string CodeCabinet, string EmpreinteAutorite);
