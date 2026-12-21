using System.Net;

namespace Vigie.Core.Almapro;

/// <summary>
/// Résolution d’un nom (DNS, NetBIOS, Tailscale), délai 2 secondes.
/// </summary>
public interface IResolveurNom
{
    IReadOnlyList<IPAddress> Resoudre(string nom, TimeSpan delai);
}
