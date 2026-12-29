using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using Vigie.Core;
using Vigie.Core.Almapro;
using Vigie.Core.Role;
using Vigie.Core.Stockage;
using Vigie.Service.Installation;
using Vigie.Texts;

namespace Vigie.App.Installation;

public sealed class FenetreInstallationVueModele : INotifyPropertyChanged
{
    private readonly FabriqueInstallation? _fabrique;
    private readonly ArgumentsLancement _arguments;
    private readonly Func<ResultatDetectionRole> _detecter;
    private readonly Func<string?> _nomServeur;
    private readonly Func<string?> _adresseServeur;
    private readonly Func<LectureMedicalProject> _lireMedical;
    private readonly Func<DemandeInstallation, ResultatInstallation>? _executerInstallation;
    private readonly Func<string, string, string, string, (bool Ok, string? Motif)>? _relierPourEssai;
    private readonly Func<EtatPoste?> _lireEtat;
    private int _etape;
    private bool _relie;
    private bool _reporteSansRelier;
    private bool _essaiRelierFait;
    private string _message = "";
    private string _messageBlocage = "";
    private string _nomCabinet = "";
    private string _nomPoste = Environment.MachineName;
    private string _dossierSauvegarde = "";
    private string _adresse = "";
    private string _codeSaisi = "";
    private string _codeAffiche = "";
    private string _resumeVerification = "";
    private IReadOnlyList<string> _lignesVerification = [];
    private bool _afficherVersionTest;
    private string _details = "";
    private string _detailsErreur = "";
    private string _champACorriger = "";
    private bool _compris;
    private bool _heureConfirmee;
    private bool? _serveurTravail;
    private bool _choixManuel;
    private bool _installationEnCours;
    private bool _codeVisible;
    private string _role = "";
    private string _roleDetecte = "";
    private ResultatDetectionRole? _detection;

    public FenetreInstallationVueModele(
        ArgumentsLancement arguments,
        Func<ResultatDetectionRole> detecter,
        Func<LectureMedicalProject> lireMedical,
        Func<string?>? nomServeur = null,
        Func<string?>? adresseServeur = null,
        FabriqueInstallation? fabrique = null,
        Func<DemandeInstallation, ResultatInstallation>? executerInstallation = null,
        Func<string, string, string, string, (bool Ok, string? Motif)>? relierPourEssai = null,
        Func<EtatPoste?>? lireEtat = null)
    {
        _arguments = arguments;
        _detecter = detecter;
        _lireMedical = lireMedical;
        _nomServeur = nomServeur ?? (() => null);
        _adresseServeur = adresseServeur ?? (() => null);
        _fabrique = fabrique;
        _executerInstallation = executerInstallation;
        _relierPourEssai = relierPourEssai;
        _lireEtat = lireEtat ?? (() => null);
        Continuer = new CommandeSimple(() => _ = AvancerAsync(), PeutAvancer);
        ChoixRoles =
        [
            new ChoixRole("serveur", Textes.Lire("install.role.choisir_serveur")),
            new ChoixRole("posteCabinet", Textes.Lire("install.role.choisir_poste")),
            new ChoixRole("posteUnique", Textes.Lire("install.role.choisir_unique")),
            new ChoixRole("posteADistance", Textes.Lire("install.role.choisir_distant")),
            new ChoixRole("posteAccesDistant", Textes.Lire("install.role.choisir_acces")),
        ];
        ConfirmerHeure = new CommandeSimple(() => HeureConfirmee = true);
        ServeurTravailOui = new CommandeSimple(() => ServeurAussiTravail = true);
        ServeurTravailNon = new CommandeSimple(() => ServeurAussiTravail = false);
        IgnorerSauvegarde = new CommandeSimple(() =>
        {
            DossierSauvegarde = "";
            Message = Textes.Lire("install.sauvegarde.je_ne_sais_pas");
        });
        ParcourirSauvegarde = new CommandeSimple(ParcourirDossierSauvegarde);
        CopierCode = new CommandeSimple(() =>
        {
            if (!string.IsNullOrEmpty(CodeAffiche))
            {
                Clipboard.SetText(CodeAffiche);
            }
        });
        ContinuerSansRelier = new CommandeSimple(() =>
        {
            _reporteSansRelier = true;
            Message = Textes.Lire("relier.plus_tard");
            CodeSortie = 0;
            RafraichirEtape();
        });
        ChercherServeur = new CommandeSimple(() => _ = ChercherServeurAsync());
        CorrigerRole = new CommandeSimple(() =>
        {
            ChoixManuel = true;
            EffacerBlocage();
        });
        ChoisirRole = new CommandeRole(r =>
        {
            Role = r;
            ChoixManuel = false;
            EffacerBlocage();
        });
        Message = Textes.Lire("install.bienvenue");
    }

    public static FenetreInstallationVueModele CreerProduction(
        FabriqueInstallation fabrique,
        ArgumentsLancement arguments)
    {
        var sondeServeur = new SondeServeurVigieWindows();
        var sondePartage = new SondePartageAlmaproWindows();
        var detecteur = new DetecteurRole(sondeServeur, sondePartage);
        var lecteur = new LecteurMedicalProject();
        return new FenetreInstallationVueModele(
            arguments,
            () => detecteur.Detecter(lecteur.LireDepuisDossierWindows()),
            () => lecteur.LireDepuisDossierWindows(),
            () => sondeServeur.DernierNomWindows,
            () => sondeServeur.DerniereAdresse,
            fabrique,
            lireEtat: LireEtatProduction);
    }

    private static EtatPoste? LireEtatProduction()
    {
        try
        {
            return MagasinVigie.Ouvrir(MagasinVigie.RacineParDefaut).Etat;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event Action<string>? DemanderFocus;

    public Func<string?>? ChoisirDossier { get; set; }

    public ICommand Continuer { get; }

    public ICommand CorrigerRole { get; }

    public ICommand ConfirmerHeure { get; }

    public ICommand ServeurTravailOui { get; }

    public ICommand ServeurTravailNon { get; }

    public ICommand IgnorerSauvegarde { get; }

    public ICommand ParcourirSauvegarde { get; }

    public ICommand CopierCode { get; }

    public ICommand ContinuerSansRelier { get; }

    public ICommand ChercherServeur { get; }

    public ICommand ChoisirRole { get; }

    public IReadOnlyList<ChoixRole> ChoixRoles { get; }

    public string LibelleDetails => Textes.Lire("install.details");

    public int CodeSortie { get; private set; } = 1;

    public string Titre => Textes.Lire("install.titre");

    public string LibelleContinuer => AfficherRelier
        ? Textes.Lire(_essaiRelierFait ? "relier.reessayer" : "relier.relier")
        : Textes.Lire(_etape >= 3 ? "install.ferme" : "install.continuer");

    public string TitreEtape => Textes.Lire(_etape switch
    {
        0 => "install.etape.accueil",
        1 => "install.etape.role",
        2 => "install.etape.infos",
        3 when AfficherRelier => "install.etape.relier",
        _ => "install.etape.fin",
    });

    public string LibelleProgression => string.Format(
        CultureInfo.GetCultureInfo("fr-FR"),
        Textes.Lire("install.etape.progression"),
        Math.Min(_etape + 1, 4),
        4);

    public string LibelleCompris => Textes.Lire("install.jai_compris");

    public string Avertissement => Textes.Lire("commun.avertissement");

    public string Independance => Textes.Lire("commun.independance");

    public string LibelleCorriger => Textes.Lire("install.role.corriger");

    public string LibelleNomCabinet => Textes.Lire("install.nom_cabinet");

    public string LibelleNomPoste => Textes.Lire("install.nom_poste");

    public string AideNomPoste => Textes.Lire("install.nom_poste.aide");

    public string LibelleSauvegarde => string.IsNullOrWhiteSpace(DossierSauvegarde)
        ? Textes.Lire("install.sauvegarde.inconnu")
        : string.Format(Textes.Lire("install.sauvegarde"), DossierSauvegarde);

    public string LibelleSauvegardeFacultatif => Textes.Lire("install.sauvegarde.facultatif");

    public string LibelleIgnorerSauvegarde => Textes.Lire("install.sauvegarde.ignorer");

    public string LibelleParcourir => Textes.Lire("install.sauvegarde.parcourir");

    public string LibelleHeure => string.Format(
        CultureInfo.GetCultureInfo("fr-FR"),
        Textes.Lire("install.heure_locale"),
        TimeZoneInfo.Local.DisplayName,
        DateTime.Now.ToString("HH:mm", CultureInfo.GetCultureInfo("fr-FR")));

    public string LibelleHeureOui => Textes.Lire("install.heure_oui");

    public string LibelleServeurTravail => Textes.Lire("install.serveur_travail");

    public string LibelleServeurTravailOui => Textes.Lire("install.serveur_travail.oui");

    public string LibelleServeurTravailNon => Textes.Lire("install.serveur_travail.non");

    public string LibelleContinuerSans => Textes.Lire("relier.continuer_sans");

    public string LibelleChercher => Textes.Lire("relier.chercher");

    public string LibelleAdresse => Textes.Lire("install.adresse_serveur");

    public string LibelleCode => Textes.Lire("relier.code");

    public string LibelleAfficherCode => Textes.Lire("relier.afficher_code");

    public bool AfficherCodeMasque => AfficherRelier && !_codeVisible;

    public bool AfficherCodeClair => AfficherRelier && _codeVisible;

    public string LibelleRelier => Textes.Lire("relier.relier");

    public string RappelCode => Textes.Lire("install.code.rappel");

    public string LibelleCopier => Textes.Lire("install.code.copier");

    public string LibelleCodeCabinet => Textes.Lire("relier.code");

    public string TitreVerification => Textes.Lire("verif.titre_ok");

    public IReadOnlyList<string> LignesVerification => _lignesVerification;

    public bool AfficherVersionTest => _afficherVersionTest;

    public string TexteVersionTest => Textes.Lire("verif.version_test");

    public bool AfficherListeVerification =>
        AfficherVerificationLocale && _lignesVerification.Count > 0;

    public bool AfficherResumeVerification =>
        AfficherVerificationLocale && _lignesVerification.Count == 0;

    public string LibelleInstaller => Textes.Lire("install.installer");

    public string LibelleEnCours => Textes.Lire("install.en_cours");

    public bool AfficherAvertissement => _etape == 0;

    public bool AfficherRole => _etape == 1;

    public bool AfficherInfos => _etape == 2;

    public bool AfficherResultat => _etape >= 3 && (!EstClientARelier || _relie || _reporteSansRelier);

    public bool AfficherCodeServeur => AfficherResultat && Role == "serveur" && !string.IsNullOrEmpty(CodeAffiche);

    public bool AfficherRelier => EstClientARelier && _etape == 3 && !_relie && !_reporteSansRelier;

    public bool AfficherAdresse => Role is "posteCabinet" or "posteADistance" && (_etape == 2 || AfficherRelier);

    public bool AfficherVerificationLocale =>
        AfficherResultat
        && !string.IsNullOrWhiteSpace(ResumeVerification)
        && (!EstClientARelier || _relie);

    private bool EstClientARelier => Role is "posteCabinet" or "posteADistance";

    public bool AfficherNomCabinet => Role is "serveur" or "posteUnique";

    public bool AfficherHeure => Role is "serveur" or "posteUnique";

    public bool AfficherServeurTravail => Role == "serveur";

    public bool AfficherCorrigerRole =>
        AfficherRole
        && _detection?.DemandeExplicite != true
        && !ChoixManuel
        && !string.IsNullOrWhiteSpace(_roleDetecte);

    public bool AfficherBlocage => !string.IsNullOrWhiteSpace(MessageBlocage);

    public bool AfficherProgression => InstallationEnCours;

    public bool AfficherDetailsErreur => !string.IsNullOrWhiteSpace(DetailsErreur);

    public bool AfficherDetailsResultat => AfficherResultat && !string.IsNullOrWhiteSpace(Details);

    public int Etape => _etape;

    public bool Compris
    {
        get => _compris;
        set
        {
            _compris = value;
            OnPropertyChanged();
            (Continuer as CommandeSimple)?.Rafraichir();
        }
    }

    public bool HeureConfirmee
    {
        get => _heureConfirmee;
        set
        {
            _heureConfirmee = value;
            OnPropertyChanged();
            if (value)
            {
                EffacerBlocage();
            }
        }
    }

    public bool? ServeurAussiTravail
    {
        get => _serveurTravail;
        set
        {
            _serveurTravail = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ServeurTravailOuiChoisi));
            OnPropertyChanged(nameof(ServeurTravailNonChoisi));
            if (value is not null)
            {
                EffacerBlocage();
            }
        }
    }

    public bool ServeurTravailOuiChoisi
    {
        get => ServeurAussiTravail == true;
        set
        {
            if (value)
            {
                ServeurAussiTravail = true;
            }
        }
    }

    public bool ServeurTravailNonChoisi
    {
        get => ServeurAussiTravail == false;
        set
        {
            if (value)
            {
                ServeurAussiTravail = false;
            }
        }
    }

    public bool ChoixManuel
    {
        get => _choixManuel;
        set
        {
            _choixManuel = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AfficherChoixManuel));
            OnPropertyChanged(nameof(AfficherCorrigerRole));
        }
    }

    public bool AfficherChoixManuel => ChoixManuel || _detection?.DemandeExplicite == true;

    public bool InstallationEnCours
    {
        get => _installationEnCours;
        private set
        {
            _installationEnCours = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AfficherProgression));
            (Continuer as CommandeSimple)?.Rafraichir();
        }
    }

    public string Message
    {
        get => _message;
        private set
        {
            _message = value;
            OnPropertyChanged();
        }
    }

    public string MessageBlocage
    {
        get => _messageBlocage;
        private set
        {
            _messageBlocage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AfficherBlocage));
        }
    }

    public string ChampACorriger
    {
        get => _champACorriger;
        private set
        {
            _champACorriger = value;
            OnPropertyChanged();
        }
    }

    public string NomCabinet
    {
        get => _nomCabinet;
        set
        {
            _nomCabinet = value;
            OnPropertyChanged();
            if (!string.IsNullOrWhiteSpace(value))
            {
                EffacerBlocage();
            }
        }
    }

    public string NomPoste
    {
        get => _nomPoste;
        set
        {
            _nomPoste = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(NomPosteValide));
            OnPropertyChanged(nameof(MessageNomPoste));
            if (NomPosteValide)
            {
                EffacerBlocage();
            }
        }
    }

    public bool NomPosteValide => ValidationNomPoste.EstValide(NomPoste);

    public string MessageNomPoste => NomPosteValide ? AideNomPoste : Textes.Lire("install.nom_poste.a_corriger");

    public string DossierSauvegarde
    {
        get => _dossierSauvegarde;
        set
        {
            _dossierSauvegarde = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LibelleSauvegarde));
        }
    }

    public string Adresse
    {
        get => _adresse;
        set
        {
            _adresse = value;
            OnPropertyChanged();
        }
    }

    public string CodeSaisi
    {
        get => _codeSaisi;
        set
        {
            _codeSaisi = value;
            OnPropertyChanged();
        }
    }

    public bool CodeVisible
    {
        get => _codeVisible;
        set
        {
            _codeVisible = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AfficherCodeMasque));
            OnPropertyChanged(nameof(AfficherCodeClair));
        }
    }

    public string CodeAffiche
    {
        get => _codeAffiche;
        private set
        {
            _codeAffiche = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AfficherCodeServeur));
        }
    }

    public string ResumeVerification
    {
        get => _resumeVerification;
        private set
        {
            _resumeVerification = value;
            OnPropertyChanged();
        }
    }

    public string Details
    {
        get => _details;
        private set
        {
            _details = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AfficherDetailsResultat));
        }
    }

    public string DetailsErreur
    {
        get => _detailsErreur;
        private set
        {
            _detailsErreur = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AfficherDetailsErreur));
        }
    }

    public string Role
    {
        get => _role;
        private set
        {
            _role = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AfficherNomCabinet));
            OnPropertyChanged(nameof(AfficherHeure));
            OnPropertyChanged(nameof(AfficherServeurTravail));
            OnPropertyChanged(nameof(AfficherAdresse));
            OnPropertyChanged(nameof(AfficherRelier));
            OnPropertyChanged(nameof(AfficherCodeMasque));
            OnPropertyChanged(nameof(AfficherCodeClair));
            OnPropertyChanged(nameof(AfficherVerificationLocale));
            OnPropertyChanged(nameof(AfficherListeVerification));
            OnPropertyChanged(nameof(AfficherResumeVerification));
            OnPropertyChanged(nameof(TitreEtape));
            OnPropertyChanged(nameof(LibelleContinuer));
            OnPropertyChanged(nameof(AfficherCodeServeur));
            foreach (var choix in ChoixRoles)
            {
                choix.EstChoisi = string.Equals(choix.Role, value, StringComparison.Ordinal);
            }
        }
    }

    public bool ExecuterSilencieux()
    {
        DetecterRole();
        if (_detection?.DemandeExplicite == true)
        {
            Role = string.IsNullOrWhiteSpace(_arguments.CodeCabinet) ? "serveur" : "posteCabinet";
            _roleDetecte = Role;
        }

        if (AfficherNomCabinet && string.IsNullOrWhiteSpace(NomCabinet))
        {
            NomCabinet = "Cabinet";
        }

        HeureConfirmee = true;
        if (AfficherServeurTravail && ServeurAussiTravail is null)
        {
            ServeurAussiTravail = true;
        }

        if (!ValidationNomPoste.EstValide(NomPoste))
        {
            NomPoste = Environment.MachineName.Replace('_', '-');
        }

        if (!Installer())
        {
            return false;
        }

        if (Role is "posteCabinet" or "posteADistance" && !string.IsNullOrWhiteSpace(_arguments.CodeCabinet))
        {
            return Relier(_arguments.CodeCabinet);
        }

        return CodeSortie == 0;
    }

    public void DetecterRole()
    {
        _detection = _detecter();
        _roleDetecte = _detection.Role ?? "";
        var lecture = _lireMedical();
        DossierSauvegarde = lecture.CheminSauvegarde ?? "";
        Adresse = _adresseServeur() ?? "";
        if (_detection.DemandeExplicite)
        {
            Message = _detection.Etape == 1
                ? string.Format(Textes.Lire("install.role.question"), _nomServeur() ?? "")
                : Textes.Lire("install.role.question_simple");
            ChoixManuel = true;
            Role = "";
        }
        else
        {
            Role = _detection.Role ?? "";
            Message = TexteRole(Role);
            ChoixManuel = false;
        }

        OnPropertyChanged(nameof(AfficherCorrigerRole));
        OnPropertyChanged(nameof(AfficherChoixManuel));
        OnPropertyChanged(nameof(AfficherAdresse));
    }

    internal Task AvancerPourEssaiAsync() => AvancerAsync();

    private async Task AvancerAsync()
    {
        if (InstallationEnCours)
        {
            return;
        }

        try
        {
            if (_etape == 0)
            {
                if (!Compris)
                {
                    SignalerBlocage(Textes.Lire("install.compris.manquant"), "compris");
                    return;
                }

                EffacerBlocage();
                _etape = 1;
                await Task.Run(DetecterRole).ConfigureAwait(true);
            }
            else if (_etape == 1)
            {
                if (string.IsNullOrWhiteSpace(Role))
                {
                    SignalerBlocage(Textes.Lire("install.role.manquant"), "role");
                    return;
                }

                EffacerBlocage();
                _etape = 2;
                Message = Textes.Lire("install.nom_poste");
            }
            else if (_etape == 2)
            {
                if (!ValiderInfos())
                {
                    return;
                }

                EffacerBlocage();
                Message = Textes.Lire("install.en_cours");
                InstallationEnCours = true;
                bool ok;
                try
                {
                    ok = await Task.Run(Installer).ConfigureAwait(true);
                }
                finally
                {
                    InstallationEnCours = false;
                }

                if (!ok)
                {
                    if (!string.IsNullOrEmpty(CodeAffiche))
                    {
                        _etape = 3;
                    }

                    return;
                }

                _etape = 3;
                PreparerAppairageDepuisEtat();
                if (AfficherRelier)
                {
                    NoterParcoursClient("Appairage client ; etape ; saisie.");
                    await ChercherServeurAsync().ConfigureAwait(true);
                }
            }
            else if (_etape == 3 && AfficherRelier)
            {
                NoterParcoursClient("Appairage client ; etape ; soumission.");
                if (string.IsNullOrWhiteSpace(CodeSaisi))
                {
                    SignalerBlocage(Textes.Lire("relier.code.manquant"), "code");
                    RafraichirEtape();
                    return;
                }

                InstallationEnCours = true;
                bool relie;
                try
                {
                    relie = await Task.Run(() => Relier(CodeSaisi)).ConfigureAwait(true);
                }
                finally
                {
                    InstallationEnCours = false;
                }

                _essaiRelierFait = true;
                if (!relie)
                {
                    RafraichirEtape();
                    return;
                }

                _relie = true;
                _etape = 4;
                if (!string.IsNullOrWhiteSpace(ResumeVerification) && ResumeVerification.StartsWith(Textes.Lire("verif.titre_ok"), StringComparison.Ordinal))
                {
                    Message = Textes.Lire("relier.reussi");
                }
            }
            else
            {
                Application.Current?.Windows.OfType<FenetreInstallation>().FirstOrDefault()?.Close();
            }
        }
        catch (Exception ex)
        {
            InstallationEnCours = false;
            AfficherEchec(Textes.Lire("install.echec"), ex.GetType().Name + " : " + ex.Message);
        }

        RafraichirEtape();
    }

    private bool ValiderInfos()
    {
        if (!NomPosteValide)
        {
            SignalerBlocage(Textes.Lire("install.nom_poste.a_corriger"), "nomPoste");
            return false;
        }

        if (AfficherNomCabinet && string.IsNullOrWhiteSpace(NomCabinet))
        {
            SignalerBlocage(Textes.Lire("install.nom_cabinet.manquant"), "nomCabinet");
            return false;
        }

        if (AfficherHeure && !HeureConfirmee)
        {
            SignalerBlocage(Textes.Lire("install.heure.manquant"), "heure");
            return false;
        }

        if (AfficherServeurTravail && ServeurAussiTravail is null)
        {
            SignalerBlocage(Textes.Lire("install.serveur_travail.manquant"), "serveurTravail");
            return false;
        }

        return true;
    }

    private bool PeutAvancer() => !InstallationEnCours && (_etape != 0 || Compris);

    private bool Installer()
    {
        if (_executerInstallation is null && _fabrique is null)
        {
            CodeSortie = 0;
            ResumeVerification = Textes.Lire("verif.titre_ok");
            DetailsErreur = "";
            return true;
        }

        var programme = LimitesInstallation.DossierProgrammeParDefaut;
        var demande = new DemandeInstallation
        {
            Role = Role,
            RoleDetecte = string.IsNullOrWhiteSpace(_roleDetecte) ? Role : _roleDetecte,
            NomCabinet = NomCabinet,
            Fuseau = TimeZoneInfo.Local.Id,
            NomPoste = NomPoste,
            AdresseServeur = string.IsNullOrWhiteSpace(Adresse) ? null : Adresse,
            DossierSauvegardeAlmapro = string.IsNullOrWhiteSpace(DossierSauvegarde) ? null : DossierSauvegarde,
            ServeurAussiPosteDeTravail = ServeurAussiTravail,
            DossierProgramme = programme,
            RacineDonnees = Vigie.Core.Stockage.MagasinVigie.RacineParDefaut,
            CheminService = Path.Combine(programme, "Vigie.Service.exe"),
            CheminTray = Path.Combine(programme, "Vigie.Tray.exe"),
            CheminApp = Path.Combine(programme, "Vigie.App.exe"),
            EstVersionDeTest = IdentiteFabricationVigie.Production.EstVersionDeTest,
        };
        var resultat = _executerInstallation is not null
            ? _executerInstallation(demande)
            : _fabrique!.Installation.Executer(demande);
        AfficherVerification(resultat);
        if (resultat.CodeCabinet is not null && Role == "serveur")
        {
            CodeAffiche = resultat.CodeCabinet;
            if (resultat.Ok)
            {
                Message = Textes.Lire("install.fin.serveur");
            }
            else
            {
                var cles = ClesEnEchec(resultat);
                Message = string.Format(Textes.Lire("install.code_non_verifie"), resultat.CodeCabinet, cles);
                ResumeVerification = Message;
            }
        }

        CodeSortie = resultat.Ok ? 0 : 1;
        if (!resultat.Ok)
        {
            AfficherEchec(
                string.IsNullOrEmpty(CodeAffiche) ? TexteEchec(resultat) : Message,
                DetailsDepuisResultat(resultat));
            if (!string.IsNullOrEmpty(CodeAffiche))
            {
                Message = string.Format(
                    Textes.Lire("install.code_non_verifie"),
                    CodeAffiche,
                    ClesEnEchec(resultat));
            }
        }
        else
        {
            DetailsErreur = "";
        }

        return resultat.Ok;
    }

    private async Task ChercherServeurAsync()
    {
        var adresseAvant = Adresse;
        Message = Role == "posteADistance"
            ? Textes.Lire("relier.distance")
            : Textes.Lire("relier.recherche");
        await Task.Run(() => _ = _detecter()).ConfigureAwait(true);
        var trouvee = _adresseServeur();
        if (!string.IsNullOrWhiteSpace(trouvee))
        {
            Adresse = trouvee;
            NoterParcoursClient("Appairage client ; decouverte ; serveur trouve.");
            Message = string.Format(
                Role == "posteADistance" ? Textes.Lire("relier.distance.trouve") : Textes.Lire("relier.trouve"),
                Adresse);
            return;
        }

        if (string.IsNullOrWhiteSpace(Adresse))
        {
            Adresse = adresseAvant;
        }

        if (string.IsNullOrWhiteSpace(Adresse))
        {
            Adresse = LireAdresseEtat() ?? "";
        }

        NoterParcoursClient("Appairage client ; decouverte ; aucun serveur trouve.");
        Message = Role == "posteADistance"
            ? Textes.Lire("relier.distance.introuvable")
            : Textes.Lire("relier.introuvable");
    }

    private void PreparerAppairageDepuisEtat()
    {
        var etat = _lireEtat();
        if (etat is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(Role)
            && etat.Role is "posteCabinet" or "posteADistance"
            && !etat.Appairage.Relie)
        {
            Role = etat.Role;
        }

        if (string.IsNullOrWhiteSpace(Adresse) && !string.IsNullOrWhiteSpace(etat.Appairage.AdresseServeur))
        {
            Adresse = etat.Appairage.AdresseServeur;
        }
    }

    private string? LireAdresseEtat()
    {
        var adresse = _lireEtat()?.Appairage.AdresseServeur;
        return string.IsNullOrWhiteSpace(adresse) ? null : adresse;
    }

    private void NoterParcoursClient(string message)
    {
        if (_fabrique is null)
        {
            return;
        }

        RelieurCabinet.NoterParcours(MagasinVigie.RacineParDefaut, message);
    }

    private bool Relier(string code)
    {
        var hote = string.IsNullOrWhiteSpace(Adresse) ? _adresseServeur() : Adresse;
        if (string.IsNullOrWhiteSpace(hote))
        {
            Message = Textes.Lire("relier.introuvable");
            return false;
        }

        bool ok;
        string? motif;
        if (_relierPourEssai is not null)
        {
            (ok, motif) = _relierPourEssai(hote, code, NomPoste, Role);
        }
        else if (_fabrique is null)
        {
            Message = Textes.Lire("relier.reussi");
            return true;
        }
        else
        {
            (ok, motif) = _fabrique.Relieur.RelierAsync(
                Vigie.Core.Stockage.MagasinVigie.RacineParDefaut,
                hote,
                code,
                NomPoste,
                Role,
                nomWindowsServeur: _nomServeur()).GetAwaiter().GetResult();
        }

        Message = ok
            ? Textes.Lire("relier.reussi")
            : motif switch
            {
                "fenetreFermee" => Textes.Lire("relier.fenetre_fermee"),
                "essaisEpuises" => Textes.Lire("relier.essais_epuises"),
                "preuveRefusee" => Textes.Lire("relier.code_faux"),
                "tlsRefuse" or "tls_refuse" => Textes.Lire("relier.tls"),
                "autoriteRefusee" => Textes.Lire("relier.autorite"),
                "reseau" => Textes.Lire("relier.reseau"),
                "enregistrement" => Textes.Lire("relier.enregistrement"),
                "technique" or "pfxInterdit" => Textes.Lire("relier.technique"),
                _ => Textes.Lire("relier.technique"),
            };
        CodeSortie = ok ? 0 : 1;
        return ok;
    }

    private void AfficherVerification(ResultatInstallation resultat)
    {
        if (resultat.Verification is null)
        {
            ResumeVerification = resultat.Motif == "portsOccupes"
                ? Textes.Lire("verif.ports_occupes")
                : Textes.Lire("verif.titre_probleme");
            return;
        }

        Details = Textes.Lire("verif.details.technique");
        if (resultat.Ok)
        {
            _lignesVerification = ConstruireLignesVerification(resultat.Verification);
            _afficherVersionTest = resultat.Verification.Points.Any(p =>
                p.Cle == "verif.version_test" && p.Niveau == Vigie.Core.Niveau.Information);
            ResumeVerification = Textes.Lire("verif.titre_ok");
            Message = Textes.Lire("verif.titre_ok");
        }
        else
        {
            _lignesVerification = [];
            _afficherVersionTest = false;
            var lignes = resultat.Verification.Points
                .Where(p => p.Niveau != Vigie.Core.Niveau.SansObjet)
                .Select(p => Textes.Existe(p.Cle) ? Textes.Lire(p.Cle) : p.Cle)
                .ToArray();
            ResumeVerification = Textes.Lire("verif.titre_probleme")
                + Environment.NewLine
                + string.Join(Environment.NewLine, lignes);
            Message = Textes.Lire("verif.titre_probleme");
        }

        OnPropertyChanged(nameof(LignesVerification));
        OnPropertyChanged(nameof(AfficherVersionTest));
        OnPropertyChanged(nameof(AfficherListeVerification));
        OnPropertyChanged(nameof(AfficherResumeVerification));
    }

    private static IReadOnlyList<string> ConstruireLignesVerification(ResultatVerificationInstallation verification)
    {
        var points = verification.Points;
        var lignes = new List<string>();
        var veilleOk = points.Any(p => p.Cle == "verif.veille" && p.Niveau == Vigie.Core.Niveau.EnOrdre);
        var demarrageOk = points.Any(p => p.Cle == "verif.demarrage" && p.Niveau == Vigie.Core.Niveau.EnOrdre);
        if (veilleOk && demarrageOk)
        {
            lignes.Add(Textes.Lire("verif.veille_demarrage"));
        }
        else
        {
            if (veilleOk)
            {
                lignes.Add(Textes.Lire("verif.veille"));
            }

            if (demarrageOk)
            {
                lignes.Add(Textes.Lire("verif.demarrage"));
            }
        }

        if (points.Any(p => p.Cle == "verif.protege" && p.Niveau == Vigie.Core.Niveau.EnOrdre))
        {
            lignes.Add(Textes.Lire("verif.protege"));
        }

        if (points.Any(p => p.Cle == "verif.reseau_serveur" && p.Niveau == Vigie.Core.Niveau.EnOrdre))
        {
            lignes.Add(Textes.Lire("verif.reseau_serveur"));
        }

        if (points.Any(p => p.Cle == "verif.icone" && p.Niveau == Vigie.Core.Niveau.EnOrdre))
        {
            lignes.Add(Textes.Lire("verif.icone"));
        }

        return lignes;
    }

    public void AppliquerVerificationPourEssai(ResultatInstallation resultat) => AfficherVerification(resultat);

    private void ParcourirDossierSauvegarde()
    {
        var choisi = ChoisirDossier?.Invoke();
        if (!string.IsNullOrWhiteSpace(choisi))
        {
            DossierSauvegarde = choisi;
        }
    }

    private void SignalerBlocage(string texte, string champ)
    {
        MessageBlocage = texte;
        ChampACorriger = champ;
        DemanderFocus?.Invoke(champ);
    }

    private void EffacerBlocage()
    {
        if (string.IsNullOrEmpty(MessageBlocage) && string.IsNullOrEmpty(ChampACorriger))
        {
            return;
        }

        MessageBlocage = "";
        ChampACorriger = "";
    }

    private void AfficherEchec(string texte, string details)
    {
        MessageBlocage = texte;
        DetailsErreur = details;
        Message = texte;
    }

    private static string TexteEchec(ResultatInstallation resultat) => resultat.Motif switch
    {
        "nonEleve" => Textes.Lire("install.non_eleve"),
        "portsOccupes" => Textes.Lire("verif.ports_occupes"),
        "codeCabinetIllisible" => Textes.Lire("install.code_illisible"),
        _ => Textes.Lire("install.echec"),
    };

    private static string ClesEnEchec(ResultatInstallation resultat)
    {
        if (resultat.Verification is null)
        {
            return resultat.Motif ?? "verification";
        }

        var cles = resultat.Verification.Points
            .Where(p => p.Niveau == Niveau.Probleme)
            .Select(p => p.Cle)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        return cles.Length == 0 ? "verification" : string.Join(", ", cles);
    }

    private static string DetailsDepuisResultat(ResultatInstallation resultat)
    {
        var motif = string.IsNullOrWhiteSpace(resultat.Motif) ? "inconnu" : resultat.Motif;
        var etapes = resultat.Etapes.Count == 0 ? "" : string.Join(", ", resultat.Etapes);
        var details = string.IsNullOrWhiteSpace(etapes) ? motif : motif + " — " + etapes;
        if (resultat.Verification is not null && !resultat.Ok)
        {
            details += " — " + ClesEnEchec(resultat);
        }

        return details;
    }

    private static string TexteRole(string role) => role switch
    {
        "serveur" => Textes.Lire("install.role.serveur"),
        "posteUnique" => Textes.Lire("install.role.poste_unique"),
        "posteAccesDistant" => Textes.Lire("install.role.acces_distant"),
        "posteADistance" => Textes.Lire("install.role.choisir_distant"),
        _ => Textes.Lire("install.role.poste_simple"),
    };

    private void RafraichirEtape()
    {
        OnPropertyChanged(nameof(AfficherAvertissement));
        OnPropertyChanged(nameof(AfficherRole));
        OnPropertyChanged(nameof(AfficherInfos));
        OnPropertyChanged(nameof(AfficherResultat));
        OnPropertyChanged(nameof(AfficherRelier));
        OnPropertyChanged(nameof(AfficherCodeMasque));
        OnPropertyChanged(nameof(AfficherCodeClair));
        OnPropertyChanged(nameof(AfficherAdresse));
        OnPropertyChanged(nameof(AfficherVerificationLocale));
        OnPropertyChanged(nameof(AfficherListeVerification));
        OnPropertyChanged(nameof(AfficherResumeVerification));
        OnPropertyChanged(nameof(LibelleContinuer));
        OnPropertyChanged(nameof(TitreEtape));
        OnPropertyChanged(nameof(LibelleProgression));
        OnPropertyChanged(nameof(AfficherCodeServeur));
        OnPropertyChanged(nameof(AfficherCorrigerRole));
        OnPropertyChanged(nameof(AfficherChoixManuel));
        OnPropertyChanged(nameof(AfficherDetailsResultat));
        OnPropertyChanged(nameof(Etape));
        (Continuer as CommandeSimple)?.Rafraichir();
    }

    private void OnPropertyChanged([CallerMemberName] string? nom = null)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom)));
            return;
        }

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
    }
}

public sealed class ChoixRole : INotifyPropertyChanged
{
    private bool _estChoisi;

    public ChoixRole(string role, string libelle)
    {
        Role = role;
        Libelle = libelle;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Role { get; }

    public string Libelle { get; }

    public bool EstChoisi
    {
        get => _estChoisi;
        set
        {
            if (_estChoisi == value)
            {
                return;
            }

            _estChoisi = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EstChoisi)));
        }
    }
}

internal sealed class CommandeSimple : ICommand
{
    private readonly Action _action;
    private readonly Func<bool>? _peut;

    public CommandeSimple(Action action, Func<bool>? peut = null)
    {
        _action = action;
        _peut = peut;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _peut?.Invoke() ?? true;

    public void Execute(object? parameter) => _action();

    public void Rafraichir()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(() => CanExecuteChanged?.Invoke(this, EventArgs.Empty));
            return;
        }

        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}

internal sealed class CommandeRole : ICommand
{
    private readonly Action<string> _action;

    public CommandeRole(Action<string> action) => _action = action;

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => parameter is string;

    public void Execute(object? parameter)
    {
        if (parameter is string role)
        {
            _action(role);
        }
    }
}
