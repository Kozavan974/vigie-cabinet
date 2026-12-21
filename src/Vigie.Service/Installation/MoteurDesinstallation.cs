using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Vigie.Service.Reseau;

namespace Vigie.Service.Installation;

/// <summary>
/// Désinstallation propre : artefacts Vigie seulement, réglages AlmaPro conservés.
/// </summary>
public sealed class MoteurDesinstallation
{
    private readonly IElevationProcessus _elevation;
    private readonly IGestionnaireServiceWindows _service;
    private readonly IInscriptionIconeSession _icone;
    private readonly IRaccourciMenuDemarrer _raccourci;
    private readonly IGestionnairePareFeu _pareFeu;
    private readonly IMagasinClesEcdsa _magasinCles;
    private readonly IGestionnaireFichiersMisDeCote _misDeCote;
    private readonly INotifierDesinstallation _notifier;

    public MoteurDesinstallation(
        IElevationProcessus elevation,
        IGestionnaireServiceWindows service,
        IInscriptionIconeSession icone,
        IRaccourciMenuDemarrer raccourci,
        IGestionnairePareFeu pareFeu,
        IMagasinClesEcdsa magasinCles,
        IGestionnaireFichiersMisDeCote misDeCote,
        INotifierDesinstallation notifier)
    {
        _elevation = elevation;
        _service = service;
        _icone = icone;
        _raccourci = raccourci;
        _pareFeu = pareFeu;
        _magasinCles = magasinCles;
        _misDeCote = misDeCote;
        _notifier = notifier;
    }

    public ResultatDesinstallation Executer(DemandeDesinstallation demande)
    {
        ArgumentNullException.ThrowIfNull(demande);
        if (!_elevation.EstEleve())
        {
            return new ResultatDesinstallation { Ok = false, Motif = "nonEleve" };
        }

        if (demande.ProtectionActive)
        {
            return new ResultatDesinstallation { Ok = false, Motif = "protectionIndisponible" };
        }

        try
        {
            if (File.Exists(Path.Combine(demande.RacineDonnees, "etat.json")))
            {
                var magasin = MagasinVigie.Ouvrir(demande.RacineDonnees);
                if (magasin.Etat.Role is "posteCabinet" or "posteADistance")
                {
                    _notifier.SignalerAuServeurSiJoignable();
                }
            }
        }
        catch (Exception)
        {
        }

        _service.Arreter();
        FermetureProgrammesVigie.DemanderFermeture();
        _service.Supprimer();
        _icone.Retirer();
        _raccourci.Retirer();
        _pareFeu.RetirerReglesVigie();

        _misDeCote.Appliquer(demande.ChoixFichiers);

        _magasinCles.SupprimerCle(AutoriteCabinet.NomConteneurAutorite);
        _magasinCles.SupprimerCle(AutoriteCabinet.NomConteneurServeur);
        _magasinCles.SupprimerCle(AutoriteCabinet.NomConteneurPoste);

        SupprimerDossier(demande.RacineDonnees);
        if (demande.SupprimerDossierProgrammes)
        {
            SupprimerDossier(demande.DossierProgramme);
        }

        // Documents\Vigie\Rapports : jamais touché.
        _ = demande.DossierRapports;

        return new ResultatDesinstallation { Ok = true };
    }

    private static void SupprimerDossier(string dossier)
    {
        try
        {
            if (Directory.Exists(dossier))
            {
                Directory.Delete(dossier, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
