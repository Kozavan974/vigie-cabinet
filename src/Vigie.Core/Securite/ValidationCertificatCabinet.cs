using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace Vigie.Core.Securite;

/// <summary>
/// Validation TLS contre l'autorité du cabinet et la liste de révocation locale —
/// jamais le magasin Windows.
/// </summary>
public static class ValidationCertificatCabinet
{
    public static bool Valider(
        X509Certificate? certificat,
        X509Chain? _,
        SslPolicyErrors __,
        X509Certificate2 autoriteAttendue,
        ListeRevocation? revocation)
    {
        if (certificat is null)
        {
            return false;
        }

        using var present = certificat as X509Certificate2
            ?? X509CertificateLoader.LoadCertificate(certificat.GetRawCertData());
        if (!EstEmisParOuEstAutorite(present, autoriteAttendue))
        {
            return false;
        }

        var empreinte = EmpreinteCertificat.Sha256Hex(present);
        if (revocation is not null && revocation.EstRevoque(empreinte))
        {
            return false;
        }

        return present.NotBefore.ToUniversalTime() <= DateTime.UtcNow
            && present.NotAfter.ToUniversalTime() >= DateTime.UtcNow;
    }

    public static bool EstEmisParOuEstAutorite(X509Certificate2 candidat, X509Certificate2 autorite)
    {
        if (string.Equals(
                EmpreinteCertificat.Sha256Hex(candidat),
                EmpreinteCertificat.Sha256Hex(autorite),
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        using var chaine = new X509Chain();
        chaine.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chaine.ChainPolicy.CustomTrustStore.Clear();
        chaine.ChainPolicy.CustomTrustStore.Add(autorite);
        chaine.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chaine.ChainPolicy.VerificationFlags = X509VerificationFlags.NoFlag;
        return chaine.Build(candidat);
    }
}
