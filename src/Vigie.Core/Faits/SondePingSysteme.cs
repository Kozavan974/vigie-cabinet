using System.Net;
using System.Net.NetworkInformation;

namespace Vigie.Core.Faits;

/// <summary>
/// Écho ICMP borné. Seul <see cref="IPStatus.Success"/> compte comme succès.
/// </summary>
public sealed class SondePingSysteme : ISondePing
{
    public bool Envoyer(IPAddress adresse, TimeSpan delai)
    {
        ArgumentNullException.ThrowIfNull(adresse);
        try
        {
            using var ping = new Ping();
            var reponse = ping.SendPingAsync(adresse, delai).GetAwaiter().GetResult();
            return reponse.Status == IPStatus.Success;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
