using System.Net.Security;
using System.Runtime.InteropServices;
using System.Security.Authentication;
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
}
