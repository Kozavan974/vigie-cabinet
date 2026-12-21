using System.Net;
using System.Net.Sockets;

namespace Vigie.Service.Installation;

/// <summary>
/// Vérifie que TCP 47851 et UDP 47852 peuvent être liés (ports fixes, pas de repli).
/// </summary>
public sealed class DetecteurPortsVigie : IDetecteurPortsVigie
{
    public bool TcpLibre(int port)
    {
        TcpListener? ecoute = null;
        try
        {
            ecoute = new TcpListener(IPAddress.Any, port);
            ecoute.Start();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
        finally
        {
            ecoute?.Stop();
        }
    }

    public bool UdpLibre(int port)
    {
        UdpClient? client = null;
        try
        {
            client = new UdpClient(new IPEndPoint(IPAddress.Any, port));
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
        finally
        {
            client?.Dispose();
        }
    }
}
