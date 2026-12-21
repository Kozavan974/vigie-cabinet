using Vigie.Core.Protocole;
using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Vigie.Service.Reseau;

namespace Vigie.Service.Installation;

/// <summary>
/// Prévient le serveur qu’un poste relié se retire. Meilleur effort, sans journaliser de secret.
/// </summary>
public sealed class NotifierDesinstallationWindows : INotifierDesinstallation
{
    private readonly string _racineDonnees;
    private readonly IMagasinClesEcdsa _magasinCles;

    public NotifierDesinstallationWindows(string racineDonnees, IMagasinClesEcdsa magasinCles)
    {
        _racineDonnees = racineDonnees;
        _magasinCles = magasinCles;
    }

    public void SignalerAuServeurSiJoignable()
    {
        try
        {
            if (!File.Exists(Path.Combine(_racineDonnees, "etat.json")))
            {
                return;
            }

            var magasin = MagasinVigie.Ouvrir(_racineDonnees);
            var etat = magasin.Etat;
            if (etat.Role is not ("posteCabinet" or "posteADistance") || !etat.Appairage.Relie)
            {
                return;
            }

            var hote = etat.Appairage.AdresseServeur;
            if (string.IsNullOrWhiteSpace(hote))
            {
                return;
            }

            using var client = new ClientTcpCabinet(_magasinCles);
            var poste = ClientTcpCabinet.ChargerCertificatPoste(magasin.DossierAutorite, _magasinCles);
            var cheminAutorite = Path.Combine(magasin.DossierAutorite, "autorite.cer");
            if (poste is null || !File.Exists(cheminAutorite))
            {
                poste?.Dispose();
                return;
            }

            var autorite = System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadCertificate(
                File.ReadAllBytes(cheminAutorite));
            client.UtiliserCertificats(poste, autorite);
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(4));
            client.SignalerDepartAsync(hote, LimitesProtocole.PortTcp, etat.NomPoste, etat.Role, cts.Token)
                .GetAwaiter()
                .GetResult();
        }
        catch (Exception)
        {
        }
    }
}
