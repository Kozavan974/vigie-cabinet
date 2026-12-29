using Vigie.Core;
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
        int port = LimitesProtocole.PortTcp,
        string? nomWindowsServeur = null)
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
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            var etape = string.IsNullOrWhiteSpace(client.DerniereEtape) ? "connexion" : client.DerniereEtape;
            var type = string.IsNullOrWhiteSpace(client.DernierTypeErreur)
                ? ex.GetType().Name
                : client.DernierTypeErreur;
            var motif = string.IsNullOrWhiteSpace(client.MotifRefus)
                ? (ExceptionReseau.EstErreurReseau(ex) ? "reseau" : "technique")
                : client.MotifRefus;
            Noter(racineDonnees, etape, type, motif);
            return (false, motif);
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

        MagasinVigie magasin;
        try
        {
            magasin = MagasinVigie.Ouvrir(racineDonnees);
        }
        catch (Exception ex)
        {
            Noter(racineDonnees, "enregistrement", ex.GetType().Name, "enregistrement");
            return (false, "enregistrement");
        }

        client.EnregistrerCertificats(magasin.DossierAutorite);
        if (EnumerationDossierVigie.ContientFichierPfx(racineDonnees))
        {
            Noter(racineDonnees, "enregistrement", "pfxInterdit", "pfxInterdit");
            return (false, "pfxInterdit");
        }

        var empreinteAutorite = client.CertificatAutorite is null
            ? null
            : EmpreinteCertificat.Sha256Hex(client.CertificatAutorite);
        var empreintePoste = client.CertificatPoste is null
            ? null
            : EmpreinteCertificat.Sha256Hex(client.CertificatPoste);
        var finPoste = client.CertificatPoste?.NotAfter.ToUniversalTime();

        bool ecrit;
        try
        {
            ecrit = magasin.MettreAJourEtat(etat =>
            {
                etat.Appairage.Relie = true;
                etat.Appairage.AdresseServeur = hote;
                if (!string.IsNullOrWhiteSpace(nomWindowsServeur))
                {
                    etat.Appairage.NomWindowsServeur = nomWindowsServeur.Trim();
                }

                if (empreinteAutorite is not null)
                {
                    etat.Appairage.EmpreinteAutorite = empreinteAutorite;
                    if (string.IsNullOrWhiteSpace(etat.Cabinet.IdentifiantCabinet)
                        && !string.IsNullOrWhiteSpace(etat.Cabinet.NomCabinet))
                    {
                        try
                        {
                            etat.Cabinet.IdentifiantCabinet = IdentifiantCabinet.Calculer(
                                etat.Cabinet.NomCabinet,
                                empreinteAutorite);
                        }
                        catch (Exception)
                        {
                        }
                    }
                }

                if (empreintePoste is not null)
                {
                    etat.Appairage.EmpreinteCertificatPoste = empreintePoste;
                    etat.Appairage.FinCertificatPoste = finPoste;
                }
            });
        }
        catch (Exception ex)
        {
            Noter(racineDonnees, "enregistrement", ex.GetType().Name, "enregistrement");
            return (false, "enregistrement");
        }

        if (!ecrit)
        {
            Noter(racineDonnees, "enregistrement", "ecriture", "enregistrement");
            return (false, "enregistrement");
        }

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

    public static void NoterParcours(string racineDonnees, string message)
    {
        try
        {
            var journaux = Path.Combine(racineDonnees, "journaux");
            Directory.CreateDirectory(journaux);
            var journal = new JournalTechnique(journaux, LimitesStockage.Production, TimeProvider.System);
            journal.Noter(message);
        }
        catch (Exception)
        {
        }
    }

    private static void Noter(string racineDonnees, string etape, string type, string motif) =>
        NoterParcours(racineDonnees, "Appairage client ; " + etape + " ; " + type + " ; " + motif + ".");
}
