using System.IO.Pipes;
using Vigie.Core.Canal;

namespace Vigie.Service.Installation;

/// <summary>
/// Vérifie que le canal nommé accepte une connexion. Le service lui-même
/// n'est pas un appelant reconnu : un succès de Connect suffit, même si le
/// serveur referme ensuite la liaison.
/// </summary>
public sealed class SondeCanalNomme : ISondeCanalNomme
{
    private readonly string _nomCanal;
    private readonly TimeSpan _delaiMax;
    private readonly TimeSpan _delaiEssai;

    public SondeCanalNomme()
        : this(LimitesCanal.NomProduction, LimitesInstallation.DelaiSondeCanal, TimeSpan.FromMilliseconds(500))
    {
    }

    internal SondeCanalNomme(string nomCanal, TimeSpan delaiMax, TimeSpan delaiEssai)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nomCanal);
        _nomCanal = nomCanal;
        _delaiMax = delaiMax < TimeSpan.Zero ? TimeSpan.Zero : delaiMax;
        _delaiEssai = delaiEssai <= TimeSpan.Zero ? TimeSpan.FromMilliseconds(500) : delaiEssai;
    }

    public bool Joignable()
    {
        var limite = Environment.TickCount64 + (long)_delaiMax.TotalMilliseconds;
        while (true)
        {
            if (Essayer())
            {
                return true;
            }

            if (Environment.TickCount64 >= limite)
            {
                return false;
            }

            Thread.Sleep(100);
        }
    }

    private bool Essayer()
    {
        try
        {
            using var client = new NamedPipeClientStream(".", _nomCanal, PipeDirection.InOut);
            client.Connect(_delaiEssai);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
