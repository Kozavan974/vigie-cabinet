using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Vigie.Core.Stockage;
using Vigie.Service.Installation;
using Vigie.Texts;

namespace Vigie.App.Installation;

public sealed class FenetreDesinstallationVueModele : INotifyPropertyChanged
{
    private readonly FabriqueInstallation? _fabrique;
    private readonly ArgumentsLancement _arguments;
    private readonly bool _aDesFichiers;
    private readonly bool _estServeur;
    private ChoixFichiersMisDeCote _choix = ChoixFichiersMisDeCote.Garder;
    private string _compteRendu = "";
    private bool _actionTerminee;

    public FenetreDesinstallationVueModele(
        ArgumentsLancement arguments,
        bool aDesFichiers,
        bool estServeur,
        FabriqueInstallation? fabrique = null)
    {
        _arguments = arguments;
        _aDesFichiers = aDesFichiers;
        _estServeur = estServeur;
        _fabrique = fabrique;
        Lancer = new CommandeSimple(() => Executer(), () => AfficherBoutonsAvant);
        Garder = new CommandeSimple(() => Choix = ChoixFichiersMisDeCote.Garder);
        Supprimer = new CommandeSimple(() => Choix = ChoixFichiersMisDeCote.Supprimer);
    }

    public static FenetreDesinstallationVueModele CreerProduction(
        FabriqueInstallation fabrique,
        ArgumentsLancement arguments)
    {
        var serveur = false;
        try
        {
            fabrique.Acl.RouvrirSecrets(Path.Combine(MagasinVigie.RacineParDefaut, "secrets"));
            if (File.Exists(Path.Combine(MagasinVigie.RacineParDefaut, "etat.json")))
            {
                serveur = MagasinVigie.Ouvrir(MagasinVigie.RacineParDefaut).Etat.Role == "serveur";
            }
        }
        catch (Exception)
        {
        }

        return new FenetreDesinstallationVueModele(
            arguments,
            fabrique.MisDeCote.ADesFichiers(),
            serveur,
            fabrique);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ICommand Lancer { get; }

    public ICommand Garder { get; }

    public ICommand Supprimer { get; }

    public int CodeSortie { get; private set; } = 1;

    public string Titre => Textes.Lire("desinstall.titre");

    public string TitreEtape => Textes.Lire("desinstall.etape");

    public string Resume => Textes.Lire("desinstall.resume");

    public string TitreRetire => Textes.Lire("desinstall.titre_retire");

    public string RetireVeille => Textes.Lire("desinstall.retire.veille");

    public string RetireIcone => Textes.Lire("desinstall.retire.icone");

    public string RetireDonnees => Textes.Lire("desinstall.retire.donnees");

    public string TitreReste => Textes.Lire("desinstall.titre_reste");

    public string Rapports => Textes.Lire("desinstall.rapports");

    public string ReglageReseau => Textes.Lire("desinstall.reste.reseau");

    public string ReglageDecouverte => Textes.Lire("desinstall.reste.decouverte");

    public string ReglageAlmapro => Textes.Lire("desinstall.reste.almapro");

    public string ReglageAntivirus => Textes.Lire("desinstall.reste.antivirus");

    public string ReglageHeure => Textes.Lire("desinstall.reste.heure");

    public string TitreServeur => Textes.Lire("desinstall.titre_serveur");

    public string AvertissementServeur => Textes.Lire("desinstall.serveur");

    public string LibelleGarder => Textes.Lire("desinstall.garder");

    public string LibelleSupprimer => Textes.Lire("desinstall.supprimer");

    public string RemettreIndisponible => Textes.Lire("desinstall.remettre_indisponible");

    public string LibelleLancer => Textes.Lire("desinstall.lancer");

    public string LibelleAnnuler => Textes.Lire("desinstall.annuler");

    public string LibelleFermer => Textes.Lire("desinstall.fermer");

    public bool AfficherConfirmation => !_actionTerminee;

    public bool AfficherBoutonsAvant => !_actionTerminee;

    public bool AfficherBoutonFermer => _actionTerminee;

    public bool AfficherServeur => _estServeur && AfficherConfirmation;

    public bool AfficherFichiers => _aDesFichiers && AfficherConfirmation;

    public bool RemettreDisponible => false;

    public ChoixFichiersMisDeCote Choix
    {
        get => _choix;
        private set
        {
            _choix = value == ChoixFichiersMisDeCote.Remettre ? ChoixFichiersMisDeCote.Garder : value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(GarderCoche));
            OnPropertyChanged(nameof(SupprimerCoche));
        }
    }

    public bool GarderCoche => Choix == ChoixFichiersMisDeCote.Garder;

    public bool SupprimerCoche => Choix == ChoixFichiersMisDeCote.Supprimer;

    public string CompteRendu
    {
        get => _compteRendu;
        private set
        {
            _compteRendu = value;
            OnPropertyChanged();
        }
    }

    public bool Executer()
    {
        if (_actionTerminee)
        {
            return CodeSortie == 0;
        }

        if (!string.IsNullOrWhiteSpace(_arguments.CodeProtection))
        {
            // Jalon 3 : vérification réelle. Pour l’instant, le moteur refuse si la protection est active.
        }

        if (_fabrique is null)
        {
            Terminer(Textes.Lire("desinstall.suite"), 0);
            return true;
        }

        try
        {
            var programme = LimitesInstallation.DossierProgrammeParDefaut;
            var resultat = _fabrique.Desinstallation.Executer(new DemandeDesinstallation
            {
                DossierProgramme = programme,
                RacineDonnees = MagasinVigie.RacineParDefaut,
                ChoixFichiers = Choix,
                CodeProtection = _arguments.CodeProtection,
                ProtectionActive = ProtectionEstActive(),
                SupprimerDossierProgrammes = false,
            });
            if (!resultat.Ok && resultat.Motif == "nonEleve")
            {
                Terminer(Textes.Lire("desinstall.non_eleve"), 2);
                return false;
            }

            if (!resultat.Ok && resultat.Motif == "protectionIndisponible")
            {
                Terminer(Textes.Lire("desinstall.protection"), 3);
                return false;
            }

            if (!resultat.Ok && resultat.Motif == "programmesOuverts")
            {
                Terminer(Textes.Lire("desinstall.programmes_ouverts"), 3);
                return false;
            }

            if (!resultat.Ok)
            {
                Terminer(Textes.Lire("desinstall.incomplet"), 3);
                return false;
            }

            Terminer(Textes.Lire("desinstall.suite"), 0);
            return true;
        }
        catch (Exception)
        {
            Terminer(Textes.Lire("desinstall.incomplet"), 3);
            return false;
        }
    }

    private void Terminer(string compteRendu, int codeSortie)
    {
        CompteRendu = compteRendu;
        CodeSortie = codeSortie;
        _actionTerminee = true;
        OnPropertyChanged(nameof(AfficherConfirmation));
        OnPropertyChanged(nameof(AfficherBoutonsAvant));
        OnPropertyChanged(nameof(AfficherBoutonFermer));
        OnPropertyChanged(nameof(AfficherServeur));
        OnPropertyChanged(nameof(AfficherFichiers));
        if (Lancer is CommandeSimple commande)
        {
            commande.Rafraichir();
        }
    }

    private bool ProtectionEstActive()
    {
        try
        {
            _fabrique?.Acl.RouvrirSecrets(Path.Combine(MagasinVigie.RacineParDefaut, "secrets"));
            var chemin = Path.Combine(MagasinVigie.RacineParDefaut, "etat.json");
            if (!File.Exists(chemin))
            {
                return false;
            }

            return MagasinVigie.Ouvrir(MagasinVigie.RacineParDefaut).Etat.Secrets.CodeProtection.Actif;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? nom = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
