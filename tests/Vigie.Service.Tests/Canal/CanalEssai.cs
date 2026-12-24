using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Vigie.Core.Budget;
using Vigie.Core.Canal;
using Vigie.Service.Canal;

namespace Vigie.Service.Tests.Canal;

internal sealed class CanalEssai : IDisposable
{
    private readonly List<string> _journal = [];
    private readonly ServeurCanal _serveur;

    public CanalEssai(
        IVerificateurIdentite? identite = null,
        ISondeElevation? elevation = null,
        string? dossierInstallation = null,
        TimeProvider? horloge = null,
        ReleveBudget? budget = null)
    {
        Nom = "VigieEssai" + Guid.NewGuid().ToString("N");
        Horloge = horloge ?? TimeProvider.System;
        _serveur = new ServeurCanal(
            new OptionsCanal
            {
                NomCanal = Nom,
                DossierInstallation = dossierInstallation
                    ?? Path.GetDirectoryName(Environment.ProcessPath)
                    ?? AppContext.BaseDirectory,
                Identite = identite,
                Elevation = elevation,
            },
            () => null,
            message =>
            {
                lock (_journal)
                {
                    _journal.Add(message);
                }
            },
            Horloge,
            lireBudget: () => budget);
        _serveur.Demarrer();
    }

    public string Nom { get; }

    public TimeProvider Horloge { get; }

    public IReadOnlyList<string> Journal
    {
        get
        {
            lock (_journal)
            {
                return [.. _journal];
            }
        }
    }

    public ClientCanal Connecter()
    {
        var client = new ClientCanal(Nom);
        var limite = DateTime.UtcNow.AddSeconds(3);
        while (DateTime.UtcNow < limite)
        {
            if (client.Connecter(TimeSpan.FromMilliseconds(200)))
            {
                return client;
            }

            Thread.Sleep(20);
        }

        client.Dispose();
        throw new InvalidOperationException("Canal d'essai injoignable. " + string.Join(" | ", Journal));
    }

    public NamedPipeClientStream ConnecterBrut()
    {
        var tuyau = new NamedPipeClientStream(".", Nom, PipeDirection.InOut, PipeOptions.None);
        var limite = DateTime.UtcNow.AddSeconds(3);
        while (DateTime.UtcNow < limite)
        {
            try
            {
                tuyau.Connect(200);
                tuyau.ReadMode = PipeTransmissionMode.Message;
                return tuyau;
            }
            catch (TimeoutException)
            {
                Thread.Sleep(20);
            }
        }

        tuyau.Dispose();
        throw new InvalidOperationException("Canal d'essai injoignable. " + string.Join(" | ", Journal));
    }

    public static EnveloppeCanal DemandeEtat() =>
        EnveloppeCanal.Demande(TypesCanal.EtatLire, JsonSerializer.SerializeToElement(new Dictionary<string, object?>()));

    public static void EcrireBrut(NamedPipeClientStream tuyau, byte[] octets)
    {
        tuyau.Write(octets, 0, octets.Length);
        tuyau.Flush();
    }

    public static void EcrireTexte(NamedPipeClientStream tuyau, string texte) =>
        EcrireBrut(tuyau, Encoding.UTF8.GetBytes(texte));

    public static EnveloppeCanal? LireReponse(NamedPipeClientStream tuyau, TimeSpan delai)
    {
        EnveloppeCanal? enveloppe = null;
        Exception? erreur = null;
        using var fini = new ManualResetEventSlim(false);
        var fil = new Thread(() =>
        {
            try
            {
                enveloppe = LireMessage(tuyau);
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
            {
                enveloppe = null;
            }
            catch (Exception ex)
            {
                erreur = ex;
            }
            finally
            {
                fini.Set();
            }
        })
        {
            IsBackground = true,
            Name = "Vigie.EssaiLectureCanal",
        };
        fil.Start();

        if (!fini.Wait(delai))
        {
            tuyau.Dispose();
            fini.Wait(TimeSpan.FromSeconds(1));
            return null;
        }

        if (erreur is not null)
        {
            throw erreur;
        }

        return enveloppe;
    }

    private static EnveloppeCanal? LireMessage(NamedPipeClientStream tuyau)
    {
        var tampon = new byte[LimitesCanal.TailleMaxMessage + 1];
        var total = 0;
        do
        {
            var lus = tuyau.Read(tampon, total, tampon.Length - total);
            if (lus == 0)
            {
                return null;
            }

            total += lus;
        }
        while (!tuyau.IsMessageComplete);

        return LecteurEnveloppe.Lire(tampon.AsSpan(0, total), out var enveloppe) == IssueLectureCanal.Ok
            ? enveloppe
            : null;
    }

    public void Dispose() => _serveur.Dispose();
}
