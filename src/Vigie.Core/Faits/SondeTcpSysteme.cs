using System.Net;
using System.Net.Sockets;
using Vigie.Core.Almapro;

namespace Vigie.Core.Faits;

/// <summary>
/// Résout d’abord le nom (2 s), puis tente une connexion TCP bornée.
/// </summary>
public sealed class SondeTcpSysteme : ISondeTcp
{
    private readonly IResolveurNom _resolveur;

    public SondeTcpSysteme(IResolveurNom? resolveur = null)
    {
        _resolveur = resolveur ?? new ResolveurNomSysteme();
    }

    public LectureSondeTcp Sonder(string hote, int port)
    {
        if (string.IsNullOrWhiteSpace(hote) || port <= 0 || port > 65535)
        {
            return new LectureSondeTcp { NomIntrouvable = true };
        }

        var texte = hote.Trim();
        IPAddress? adresse = null;
        if (IPAddress.TryParse(texte, out var ip))
        {
            adresse = ip;
        }
        else
        {
            var resolues = _resolveur.Resoudre(texte, AnalyseReseau.DelaiDns);
            if (resolues.Count == 0)
            {
                return new LectureSondeTcp { NomIntrouvable = true };
            }

            adresse = resolues[0];
        }

        try
        {
            using var client = new TcpClient(adresse.AddressFamily);
            using var cts = new CancellationTokenSource(AnalyseReseau.DelaiTcp);
            var connexion = client.ConnectAsync(adresse, port, cts.Token);
            if (!connexion.AsTask().Wait(AnalyseReseau.DelaiTcp))
            {
                return new LectureSondeTcp();
            }

            return new LectureSondeTcp { Reussi = client.Connected };
        }
        catch (Exception)
        {
            return new LectureSondeTcp();
        }
    }
}
