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
    private readonly IGestionnaireAcl _acl;

    public MoteurDesinstallation(
        IElevationProcessus elevation,
        IGestionnaireServiceWindows service,
        IInscriptionIconeSession icone,
        IRaccourciMenuDemarrer raccourci,
        IGestionnairePareFeu pareFeu,
        IMagasinClesEcdsa magasinCles,
        IGestionnaireFichiersMisDeCote misDeCote,
        INotifierDesinstallation notifier,
        IGestionnaireAcl acl)
    {
        _elevation = elevation;
        _service = service;
        _icone = icone;
        _raccourci = raccourci;
        _pareFeu = pareFeu;
        _magasinCles = magasinCles;
        _misDeCote = misDeCote;
        _notifier = notifier;
        _acl = acl;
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

        // Second passage silencieux après un retrait déjà réussi : service et
        // données absents. La protection n'est plus lisible, et n'a plus d'objet.
        if (EstDejaRetire(demande))
        {
            return new ResultatDesinstallation { Ok = true };
        }

        var secrets = Path.Combine(demande.RacineDonnees, "secrets");
        try
        {
            _acl.RouvrirSecrets(secrets);
        }
        catch (Exception)
        {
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

        try
        {
            _service.Arreter();
        }
        catch (Exception)
        {
        }

        if (!FermetureProgrammesVigie.DemanderFermeture(demande.DelaiFermeture))
        {
            return new ResultatDesinstallation { Ok = false, Motif = "programmesOuverts" };
        }

        try
        {
            _service.Supprimer();
            _icone.Retirer();
            _raccourci.Retirer();
            _pareFeu.RetirerReglesVigie();

            _misDeCote.Appliquer(demande.ChoixFichiers);

            _magasinCles.SupprimerCle(AutoriteCabinet.NomConteneurAutorite);
            _magasinCles.SupprimerCle(AutoriteCabinet.NomConteneurServeur);
            _magasinCles.SupprimerCle(AutoriteCabinet.NomConteneurPoste);

            if (!SupprimerDossier(demande.RacineDonnees))
            {
                return new ResultatDesinstallation { Ok = false, Motif = "incomplet" };
            }

            if (demande.SupprimerDossierProgrammes && !SupprimerDossier(demande.DossierProgramme))
            {
                return new ResultatDesinstallation { Ok = false, Motif = "incomplet" };
            }
        }
        catch (Exception)
        {
            return new ResultatDesinstallation { Ok = false, Motif = "incomplet" };
        }

        // Documents\Vigie\Rapports : jamais touché.
        _ = demande.DossierRapports;

        if (Directory.Exists(demande.RacineDonnees))
        {
            return new ResultatDesinstallation { Ok = false, Motif = "incomplet" };
        }

        return new ResultatDesinstallation { Ok = true };
    }

    private bool EstDejaRetire(DemandeDesinstallation demande)
    {
        if (demande.ProtectionActive)
        {
            return false;
        }

        if (File.Exists(Path.Combine(demande.RacineDonnees, "etat.json"))
            || Directory.Exists(demande.RacineDonnees))
        {
            return false;
        }

        try
        {
            return !_service.LireEtat().Existe;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool SupprimerDossier(string dossier)
    {
        try
        {
            if (Directory.Exists(dossier))
            {
                Directory.Delete(dossier, recursive: true);
            }

            return !Directory.Exists(dossier);
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
