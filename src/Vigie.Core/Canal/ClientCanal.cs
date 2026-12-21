using System.IO.Pipes;

namespace Vigie.Core.Canal;

/// <summary>
/// Client du canal nommé local. Une connexion duplex, mode message.
/// </summary>
public sealed class ClientCanal : IDisposable
{
    private readonly string _nomCanal;
    private readonly object _verrou = new();
    private NamedPipeClientStream? _tuyau;

    public ClientCanal(string? nomCanal = null)
    {
        _nomCanal = string.IsNullOrWhiteSpace(nomCanal) ? LimitesCanal.NomProduction : nomCanal;
    }

    public bool EstConnecte
    {
        get
        {
            lock (_verrou)
            {
                return _tuyau is { IsConnected: true };
            }
        }
    }

    public bool Connecter(TimeSpan delai, CancellationToken cancellationToken = default)
    {
        lock (_verrou)
        {
            FermerSansVerrou();
            var tuyau = new NamedPipeClientStream(".", _nomCanal, PipeDirection.InOut, PipeOptions.None);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                tuyau.Connect(delai);
                tuyau.ReadMode = PipeTransmissionMode.Message;
                _tuyau = tuyau;
                return true;
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                tuyau.Dispose();
                return false;
            }
        }
    }

    public EnveloppeCanal? Echanger(EnveloppeCanal demande, CancellationToken cancellationToken = default)
    {
        if (!Envoyer(demande))
        {
            return null;
        }

        return Lire(cancellationToken);
    }

    public bool Envoyer(EnveloppeCanal message)
    {
        lock (_verrou)
        {
            if (_tuyau is not { IsConnected: true })
            {
                return false;
            }

            try
            {
                var octets = LecteurEnveloppe.Ecrire(message);
                _tuyau.Write(octets, 0, octets.Length);
                _tuyau.Flush();
                return true;
            }
            catch (IOException)
            {
                FermerSansVerrou();
                return false;
            }
            catch (ObjectDisposedException)
            {
                FermerSansVerrou();
                return false;
            }
        }
    }

    public EnveloppeCanal? Lire(CancellationToken cancellationToken = default)
    {
        NamedPipeClientStream? tuyau;
        lock (_verrou)
        {
            tuyau = _tuyau;
        }

        if (tuyau is not { IsConnected: true })
        {
            return null;
        }

        try
        {
            var tampon = new byte[LimitesCanal.TailleMaxMessage + 1];
            var total = 0;
            do
            {
                cancellationToken.ThrowIfCancellationRequested();
                var lus = tuyau.Read(tampon, total, tampon.Length - total);
                if (lus == 0)
                {
                    Fermer();
                    return null;
                }

                total += lus;
                if (total > LimitesCanal.TailleMaxMessage)
                {
                    Fermer();
                    return null;
                }
            }
            while (!tuyau.IsMessageComplete);

            if (LecteurEnveloppe.Lire(tampon.AsSpan(0, total), out var enveloppe) != IssueLectureCanal.Ok)
            {
                return null;
            }

            return enveloppe;
        }
        catch (IOException)
        {
            Fermer();
            return null;
        }
        catch (ObjectDisposedException)
        {
            return null;
        }
    }

    public void Fermer()
    {
        lock (_verrou)
        {
            FermerSansVerrou();
        }
    }

    public void Dispose() => Fermer();

    private void FermerSansVerrou()
    {
        _tuyau?.Dispose();
        _tuyau = null;
    }
}
