namespace Vigie.Service.Installation;

public interface ISondeEcoutePorts
{
    bool TcpEnEcoute(int port);

    bool UdpEnEcoute(int port);
}
