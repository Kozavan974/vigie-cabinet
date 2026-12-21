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
        CancellationToken annulation = default)
    {
        using var client = new ClientTcpCabinet(_magasinCles);
        var ok = await client.AppairerAsync(
            hote,
            LimitesProtocole.PortTcp,
            codeCabinet,
            nomPoste,
            role,
            annulation).ConfigureAwait(false);
        if (!ok)
        {
            return (false, client.MotifRefus);
        }

        var magasin = MagasinVigie.Ouvrir(racineDonnees);
        client.EnregistrerCertificats(magasin.DossierAutorite);
        if (Directory.EnumerateFiles(racineDonnees, "*.pfx", SearchOption.AllDirectories).Any())
        {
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
}
