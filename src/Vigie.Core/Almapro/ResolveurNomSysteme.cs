using System.Net;

namespace Vigie.Core.Almapro;

/// <summary>
/// Résolution système, délai maximal 2 secondes.
/// </summary>
public sealed class ResolveurNomSysteme : IResolveurNom
{
    public IReadOnlyList<IPAddress> Resoudre(string nom, TimeSpan delai)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nom);
        try
        {
            using var cts = new CancellationTokenSource(delai);
            var tache = Dns.GetHostAddressesAsync(nom, cts.Token);
            if (!tache.Wait(delai))
            {
                return [];
            }

            return tache.Result;
        }
        catch (Exception)
        {
            return [];
        }
    }
}
