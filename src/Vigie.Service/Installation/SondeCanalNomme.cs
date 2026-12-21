using System.IO.Pipes;
using Vigie.Core.Canal;

namespace Vigie.Service.Installation;

public sealed class SondeCanalNomme : ISondeCanalNomme
{
    public bool Joignable()
    {
        try
        {
            using var client = new NamedPipeClientStream(".", LimitesCanal.NomProduction, PipeDirection.InOut);
            client.Connect(500);
            return client.IsConnected;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
