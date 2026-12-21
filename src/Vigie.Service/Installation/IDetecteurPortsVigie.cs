namespace Vigie.Service.Installation;

public interface IDetecteurPortsVigie
{
    bool TcpLibre(int port);

    bool UdpLibre(int port);
}
