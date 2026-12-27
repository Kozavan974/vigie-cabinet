using System.Net.Sockets;

namespace Vigie.Service.Reseau;

internal static class ExceptionReseau
{
    public static bool EstErreurReseau(Exception ex)
    {
        for (var courant = ex; courant is not null; courant = courant.InnerException)
        {
            if (courant is IOException or SocketException or TimeoutException)
            {
                return true;
            }
        }

        return false;
    }
}
