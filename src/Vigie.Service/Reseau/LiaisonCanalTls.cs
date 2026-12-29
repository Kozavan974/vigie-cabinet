using System.Net.Security;
using System.Runtime.InteropServices;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using ChannelBindingKind = System.Security.Authentication.ExtendedProtection.ChannelBindingKind;

namespace Vigie.Service.Reseau;

internal static class LiaisonCanalTls
{
    public static byte[] LireLiaisonPointDeTerminaison(SslStream ssl)
    {
        try
        {
            var liaison = ssl.TransportContext.GetChannelBinding(ChannelBindingKind.Endpoint);
            if (liaison is null || liaison.IsInvalid)
            {
                return new byte[32];
            }

            var octets = new byte[liaison.Size];
            Marshal.Copy(liaison.DangerousGetHandle(), octets, 0, octets.Length);
            return octets;
        }
        catch (Exception)
        {
            return new byte[32];
        }
    }

    public static SslProtocols Protocoles => SslProtocols.Tls12 | SslProtocols.Tls13;

    /// <summary>
    /// TLS mutuel : le certificat du poste et l'autorité locale, sans magasin Windows.
    /// </summary>
    public static SslClientAuthenticationOptions OptionsClientMutuel(
        string hote,
        X509Certificate2 certificatPoste,
        X509Certificate2 certificatAutorite)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hote);
        ArgumentNullException.ThrowIfNull(certificatPoste);
        ArgumentNullException.ThrowIfNull(certificatAutorite);

        var extras = new X509Certificate2Collection { certificatAutorite };
        return new SslClientAuthenticationOptions
        {
            TargetHost = hote,
            ClientCertificateContext = SslStreamCertificateContext.Create(
                certificatPoste,
                extras,
                offline: true),
            ClientCertificates = new X509CertificateCollection { certificatPoste },
            EnabledSslProtocols = Protocoles,
            CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
            LocalCertificateSelectionCallback = (_, _, locaux, _, _) =>
                locaux.Count > 0 ? locaux[0] : certificatPoste,
        };
    }
}
