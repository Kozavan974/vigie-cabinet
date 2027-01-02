using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Vigie.Core.Almapro;

namespace Vigie.Core.Faits;

/// <summary>
/// Client SNTP (RFC 4330) en lecture seule. N’ajuste jamais l’horloge.
/// </summary>
public sealed class SondeSntpSysteme : ISondeSntp
{
    private readonly IResolveurNom _resolveur;
    private readonly Func<IPAddress, int, TimeSpan, bool> _essayer;

    public SondeSntpSysteme(IResolveurNom? resolveur = null)
        : this(resolveur, essayer: null)
    {
    }

    internal SondeSntpSysteme(IResolveurNom? resolveur, Func<IPAddress, int, TimeSpan, bool>? essayer)
    {
        _resolveur = resolveur ?? new ResolveurNomSysteme();
        _essayer = essayer ?? EssayerUdp;
    }

    public bool Interroger(string hote, int port, TimeSpan delai)
    {
        if (string.IsNullOrWhiteSpace(hote) || port is < 1 or > 65535)
        {
            return false;
        }

        try
        {
            var chrono = Stopwatch.StartNew();
            var adresses = Resoudre(hote.Trim(), delai, chrono);
            foreach (var adresse in adresses)
            {
                var reste = delai - chrono.Elapsed;
                if (reste <= TimeSpan.Zero)
                {
                    return false;
                }

                if (_essayer(adresse, port, reste))
                {
                    return true;
                }
            }

            return false;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private IReadOnlyList<IPAddress> Resoudre(string hote, TimeSpan delai, Stopwatch chrono)
    {
        if (IPAddress.TryParse(hote, out var ip))
        {
            return [ip];
        }

        var reste = delai - chrono.Elapsed;
        if (reste <= TimeSpan.Zero)
        {
            return [];
        }

        var dns = reste < AnalyseTeleservices.DelaiDns ? reste : AnalyseTeleservices.DelaiDns;
        return AnalyseTeleservices.OrdonnerAdressesSntp(_resolveur.Resoudre(hote, dns));
    }

    private static bool EssayerUdp(IPAddress adresse, int port, TimeSpan reste)
    {
        try
        {
            using var udp = new UdpClient(adresse.AddressFamily);
            udp.Connect(adresse, port);
            var requete = AnalyseTeleservices.CreerRequeteSntp();
            udp.Send(requete, requete.Length);

            using var cts = new CancellationTokenSource(reste);
            var reception = udp.ReceiveAsync(cts.Token).AsTask();
            if (!reception.Wait(reste))
            {
                return false;
            }

            return AnalyseTeleservices.ReponseSntpValide(reception.Result.Buffer);
        }
        catch (Exception)
        {
            return false;
        }
    }
}
