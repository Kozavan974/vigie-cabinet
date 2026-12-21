using System.Net;
using System.Net.Sockets;
using Vigie.Core.Canal;
using Vigie.Core.Protocole;

namespace Vigie.Service.Reseau;

/// <summary>
/// Écoute UDP 47852 : répond uniquement à une demande de découverte valide.
/// </summary>
public sealed class EcouteDecouverte : IDisposable
{
    private readonly int _port;
    private readonly string _nomWindows;
    private UdpClient? _udp;
    private CancellationTokenSource? _arret;
    private Task? _boucle;

    public EcouteDecouverte(int port = 0, string? nomWindows = null)
    {
        _port = port;
        _nomWindows = string.IsNullOrWhiteSpace(nomWindows) ? Environment.MachineName : nomWindows;
    }

    public int PortLocal { get; private set; }

    public void Demarrer()
    {
        if (_udp is not null)
        {
            return;
        }

        _udp = new UdpClient(_port);
        PortLocal = ((IPEndPoint)_udp.Client.LocalEndPoint!).Port;
        _arret = new CancellationTokenSource();
        _boucle = Task.Run(() => BoucleAsync(_arret.Token));
    }

    public void Dispose()
    {
        _arret?.Cancel();
        try
        {
            _boucle?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
        }

        _udp?.Dispose();
        _udp = null;
        _arret?.Dispose();
    }

    private async Task BoucleAsync(CancellationToken annulation)
    {
        while (!annulation.IsCancellationRequested && _udp is not null)
        {
            try
            {
                var resultat = await _udp.ReceiveAsync(annulation).ConfigureAwait(false);
                if (!DecouverteUdp.EstDemandeValide(resultat.Buffer))
                {
                    continue;
                }

                var reponse = DecouverteUdp.CreerReponse(_nomWindows, VersionVigie.Courante);
                await _udp.SendAsync(reponse, resultat.RemoteEndPoint, annulation).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (SocketException)
            {
                if (annulation.IsCancellationRequested)
                {
                    return;
                }
            }
            catch (ObjectDisposedException)
            {
                return;
            }
        }
    }
}
