using System.Net;
using System.Net.Sockets;

namespace Vigie.Core.Almapro;

internal static class AdressesReseau
{
    public static bool EstTailscale(IPAddress adresse)
    {
        if (adresse.AddressFamily != AddressFamily.InterNetwork)
        {
            return false;
        }

        var o = adresse.GetAddressBytes();
        // 100.64.0.0/10
        return o[0] == 100 && o[1] >= 64 && o[1] <= 127;
    }

    public static bool EstPriveeOuLocale(IPAddress adresse)
    {
        if (IPAddress.IsLoopback(adresse))
        {
            return true;
        }

        if (adresse.AddressFamily != AddressFamily.InterNetwork)
        {
            return adresse.IsIPv6LinkLocal || adresse.IsIPv6SiteLocal;
        }

        var o = adresse.GetAddressBytes();
        if (o[0] == 10)
        {
            return true;
        }

        if (o[0] == 172 && o[1] >= 16 && o[1] <= 31)
        {
            return true;
        }

        if (o[0] == 192 && o[1] == 168)
        {
            return true;
        }

        // Lien-local 169.254.0.0/16
        return o[0] == 169 && o[1] == 254;
    }

    public static bool EstPublique(IPAddress adresse) =>
        adresse.AddressFamily == AddressFamily.InterNetwork
        && !EstTailscale(adresse)
        && !EstPriveeOuLocale(adresse);
}
