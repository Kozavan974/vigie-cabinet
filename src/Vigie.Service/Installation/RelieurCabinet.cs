using Vigie.Core.Protocole;
using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Vigie.Service.Reseau;

namespace Vigie.Service.Installation;

/// <summary>
/// Relie un poste au serveur après installation. N’écrit rien avant M2 et HMAC.
/// </summary>
public sealed class RelieurCabinet
{
    private readonly IMagasinClesEcdsa _magasinCles;
    private readonly IGestionnaireServiceWindows _service;

    public RelieurCabinet(IMagasinClesEcdsa magasinCles, IGestionnaireServiceWindows service)
    {
        _magasinCles = magasinCles;
        _service = service;
    }

    public async Task<(bool Ok, string? Motif)> RelierAsync(
        string racineDonnees,
        string hote,
        string codeCabinet,
        string nomPoste,
        string role,
        CancellationToken annulation = default,
        int port = LimitesProtocole.PortTcp)
    {
        var code = GenerateurCodeCabinet.Normaliser(codeCabinet);
        using var client = new ClientTcpCabinet(_magasinCles);
        bool ok;
        try
        {
            ok = await client.AppairerAsync(
                hote,
                port,
                code,
                nomPoste,
                role,
                annulation).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Noter(racineDonnees, "connexion", ex.GetType().Name, "reseau");
            return (false, "reseau");
        }

        if (!ok)
        {
            var motif = client.MotifRefus ?? "preuveRefusee";
            Noter(
                racineDonnees,
                string.IsNullOrWhiteSpace(client.DerniereEtape) ? "appairage" : client.DerniereEtape,
                client.DernierTypeErreur ?? motif,
                motif);
            return (false, motif);
        }

        var magasin = MagasinVigie.Ouvrir(racineDonnees);
        client.EnregistrerCertificats(magasin.DossierAutorite);
        if (Directory.EnumerateFiles(racineDonnees, "*.pfx", SearchOption.AllDirectories).Any())
        {
            Noter(racineDonnees, "enregistrement", "pfxInterdit", "pfxInterdit");
            return (false, "pfxInterdit");
        }

        var etat = magasin.Etat;
        etat.Appairage.Relie = true;
        etat.Appairage.AdresseServeur = hote;
        if (client.CertificatAutorite is not null)
        {
            etat.Appairage.EmpreinteAutorite = EmpreinteCertificat.Sha256Hex(client.CertificatAutorite);
        }

        if (client.CertificatPoste is not null)
        {
            etat.Appairage.EmpreinteCertificatPoste = EmpreinteCertificat.Sha256Hex(client.CertificatPoste);
            etat.Appairage.FinCertificatPoste = client.CertificatPoste.NotAfter.ToUniversalTime();
        }

        magasin.EcrireEtat(etat);
        magasin.Journal.Noter("Appairage client ; resultat ; ok.");

        try
        {
            _service.Arreter();
            _service.Demarrer();
        }
        catch (Exception)
        {
        }

        return (true, null);
    }

    private static void Noter(string racineDonnees, string etape, string type, string motif)
    {
        try
        {
            var magasin = MagasinVigie.Ouvrir(racineDonnees);
            magasin.Journal.Noter(
                "Appairage client ; " + etape + " ; " + type + " ; " + motif + ".");
        }
        catch (Exception)
        {
        }
    }
}
