using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Org.BouncyCastle.Pkcs;

namespace Vigie.Core.Securite;

/// <summary>
/// Magasin de production : clés CNG de la machine, non exportables.
/// </summary>
public sealed class MagasinClesCng : IMagasinClesEcdsa
{
    public ECDsa CreerCle(string nomConteneur)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nomConteneur);
        if (CngKey.Exists(nomConteneur, CngProvider.MicrosoftSoftwareKeyStorageProvider, CngKeyOpenOptions.MachineKey))
        {
            using var existante = CngKey.Open(
                nomConteneur,
                CngProvider.MicrosoftSoftwareKeyStorageProvider,
                CngKeyOpenOptions.MachineKey);
            existante.Delete();
        }

        var cle = CngKey.Create(CngAlgorithm.ECDsaP256, nomConteneur, new CngKeyCreationParameters
        {
            KeyCreationOptions = CngKeyCreationOptions.MachineKey | CngKeyCreationOptions.OverwriteExistingKey,
            Provider = CngProvider.MicrosoftSoftwareKeyStorageProvider,
            ExportPolicy = CngExportPolicies.None,
            KeyUsage = CngKeyUsages.Signing,
        });
        return new ECDsaCng(cle);
    }

    public ECDsa? OuvrirCle(string nomConteneur)
    {
        if (string.IsNullOrWhiteSpace(nomConteneur)
            || !CngKey.Exists(nomConteneur, CngProvider.MicrosoftSoftwareKeyStorageProvider, CngKeyOpenOptions.MachineKey))
        {
            return null;
        }

        var cle = CngKey.Open(
            nomConteneur,
            CngProvider.MicrosoftSoftwareKeyStorageProvider,
            CngKeyOpenOptions.MachineKey);
        return new ECDsaCng(cle);
    }

    public void SupprimerCle(string nomConteneur)
    {
        if (string.IsNullOrWhiteSpace(nomConteneur)
            || !CngKey.Exists(nomConteneur, CngProvider.MicrosoftSoftwareKeyStorageProvider, CngKeyOpenOptions.MachineKey))
        {
            return;
        }

        using var cle = CngKey.Open(
            nomConteneur,
            CngProvider.MicrosoftSoftwareKeyStorageProvider,
            CngKeyOpenOptions.MachineKey);
        cle.Delete();
    }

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
        // Les clés machine restent jusqu'à désinstallation.
    }

    private static string AssainirSujet(string sujet)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sujet);
        return sujet.Trim().Replace(",", "_", StringComparison.Ordinal);
    }
}
