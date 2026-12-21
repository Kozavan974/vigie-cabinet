using System.Net.NetworkInformation;

namespace Vigie.Service.Installation;

public sealed class SondeEcoutePorts : ISondeEcoutePorts
{
    public bool TcpEnEcoute(int port)
    {
        try
        {
            return IPGlobalProperties.GetIPGlobalProperties()
                .GetActiveTcpListeners()
                .Any(e => e.Port == port);
        }
        catch (NetworkInformationException)
        {
            return false;
        }
    }

    public bool UdpEnEcoute(int port)
    {
        try
        {
            return IPGlobalProperties.GetIPGlobalProperties()
                .GetActiveUdpListeners()
                .Any(e => e.Port == port);
        }
        catch (NetworkInformationException)
        {
            return false;
        }
    }
}
