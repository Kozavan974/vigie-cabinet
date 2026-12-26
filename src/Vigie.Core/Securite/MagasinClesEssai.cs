using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Org.BouncyCastle.Pkcs;

namespace Vigie.Core.Securite;

/// <summary>
/// Magasin d'essai : clés CNG nommées uniques, hors magasin machine permanent.
/// </summary>
public sealed class MagasinClesEssai : IMagasinClesEcdsa
{
    private readonly string _prefixe = "VigieEssai-" + Guid.NewGuid().ToString("N") + "-";
    private readonly HashSet<string> _conteneurs = new(StringComparer.Ordinal);
    private readonly object _verrou = new();
    private readonly bool _exportable;
    private bool _dispose;

    public MagasinClesEssai(bool exportable = true)
    {
        _exportable = exportable;
    }

    public ECDsa CreerCle(string nomConteneur)
    {
        ObjectDisposedException.ThrowIf(_dispose, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(nomConteneur);
        var nom = NomInterne(nomConteneur);
        SupprimerCleInterne(nom);
        // Exportable par défaut : le chargement serveur peut encore passer par un PFX.
        // exportable: false reproduit la production (MagasinClesCng), clés hors magasin machine.
        var cle = CngKey.Create(CngAlgorithm.ECDsaP256, nom, new CngKeyCreationParameters
        {
            KeyCreationOptions = CngKeyCreationOptions.OverwriteExistingKey,
            Provider = CngProvider.MicrosoftSoftwareKeyStorageProvider,
            ExportPolicy = _exportable ? CngExportPolicies.AllowPlaintextExport : CngExportPolicies.None,
            KeyUsage = CngKeyUsages.Signing,
        });
        lock (_verrou)
        {
            _conteneurs.Add(nom);
        }

        return new ECDsaCng(cle);
    }

    public ECDsa? OuvrirCle(string nomConteneur)
    {
        ObjectDisposedException.ThrowIf(_dispose, this);
        if (string.IsNullOrWhiteSpace(nomConteneur))
        {
            return null;
        }

        var nom = NomInterne(nomConteneur);
        if (!CngKey.Exists(nom))
        {
            return null;
        }

        var cle = CngKey.Open(nom, CngProvider.MicrosoftSoftwareKeyStorageProvider);
        return new ECDsaCng(cle);
    }

    public void SupprimerCle(string nomConteneur)
    {
        if (string.IsNullOrWhiteSpace(nomConteneur))
        {
            return;
        }

        SupprimerCleInterne(NomInterne(nomConteneur));
    }

    private void SupprimerCleInterne(string nom)
    {
        if (!CngKey.Exists(nom))
        {
            return;
        }

        using var cle = CngKey.Open(nom, CngProvider.MicrosoftSoftwareKeyStorageProvider, CngKeyOpenOptions.None);
        cle.Delete();
        lock (_verrou)
        {
            _conteneurs.Remove(nom);
        }
    }

    private string NomInterne(string nomConteneur) => _prefixe + nomConteneur;

    public X509Certificate2 CreerCertificatAutoSigne(
        string nomConteneur,
        string sujet,
        DateTimeOffset pasAvant,
        DateTimeOffset pasApres)
    {
        using var ecdsa = CreerCle(nomConteneur);
        var demande = new CertificateRequest($"CN={AssainirSujet(sujet)}", ecdsa, HashAlgorithmName.SHA256);
        demande.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        demande.CertificateExtensions.Add(new X509KeyUsageExtension(
            X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyAgreement,
            true));
        return demande.CreateSelfSigned(pasAvant.UtcDateTime, pasApres.UtcDateTime);
    }

    public byte[] CreerDemandePkcs10(string nomConteneur, string sujet)
    {
        using var ecdsa = CreerCle(nomConteneur);
        var demande = new CertificateRequest($"CN={AssainirSujet(sujet)}", ecdsa, HashAlgorithmName.SHA256);
        return demande.CreateSigningRequest();
    }

    public X509Certificate2 EmmettreDepuisDemande(
        string nomConteneurAutorite,
        X509Certificate2 autorite,
        byte[] demandePkcs10Der,
        string sujet,
        DateTimeOffset pasAvant,
        DateTimeOffset pasApres)
    {
        ArgumentNullException.ThrowIfNull(autorite);
        ArgumentNullException.ThrowIfNull(demandePkcs10Der);
        var csr = new Pkcs10CertificationRequest(demandePkcs10Der);
        if (!csr.Verify())
        {
            throw new CryptographicException("Demande de certificat refusée.");
        }

        var spki = csr.GetCertificationRequestInfo().SubjectPublicKeyInfo.GetDerEncoded();
        var clePublique = PublicKey.CreateFromSubjectPublicKeyInfo(spki, out _);
        var demande = new CertificateRequest(
            new X500DistinguishedName($"CN={AssainirSujet(sujet)}"),
            clePublique,
            HashAlgorithmName.SHA256);
        demande.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        demande.CertificateExtensions.Add(new X509KeyUsageExtension(
            X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyAgreement,
            true));
        demande.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
            new OidCollection
            {
                new Oid("1.3.6.1.5.5.7.3.2"),
                new Oid("1.3.6.1.5.5.7.3.1"),
            },
            false));

        using var cleAutorite = OuvrirCle(nomConteneurAutorite)
            ?? throw new CryptographicException("Clé d'autorité introuvable.");
        var generateur = X509SignatureGenerator.CreateForECDsa(cleAutorite);
        var serie = new byte[8];
        RandomNumberGenerator.Fill(serie);
        serie[0] &= 0x7F;
        return demande.Create(autorite.SubjectName, generateur, pasAvant.UtcDateTime, pasApres.UtcDateTime, serie);
    }

    public void Dispose()
    {
        if (_dispose)
        {
            return;
        }

        _dispose = true;
        string[] noms;
        lock (_verrou)
        {
            noms = _conteneurs.ToArray();
            _conteneurs.Clear();
        }

        foreach (var nom in noms)
        {
            try
            {
                SupprimerCleInterne(nom);
            }
            catch (CryptographicException)
            {
                // Nettoyage best-effort en fin de test.
            }
        }
    }

    private static string AssainirSujet(string sujet)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sujet);
        return sujet.Trim().Replace(",", "_", StringComparison.Ordinal);
    }
}
