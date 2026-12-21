using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using Vigie.Core;
using Vigie.Core.Almapro;
using Vigie.Core.Role;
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
    private int _etape;
    private string _message = "";
    private string _nomCabinet = "";
    private string _nomPoste = Environment.MachineName;
    private string _dossierSauvegarde = "";
    private string _adresse = "";
    private string _codeSaisi = "";
    private string _codeAffiche = "";
    private string _resumeVerification = "";
    private string _details = "";
    private bool _compris;
    private bool _heureConfirmee;
    private bool? _serveurTravail;
    private bool _choixManuel;
    private string _role = "";
    private string _roleDetecte = "";
    private ResultatDetectionRole? _detection;

    public FenetreInstallationVueModele(
        ArgumentsLancement arguments,
        Func<ResultatDetectionRole> detecter,
        Func<LectureMedicalProject> lireMedical,
        Func<string?>? nomServeur = null,
        Func<string?>? adresseServeur = null,
        FabriqueInstallation? fabrique = null)
    {
        _arguments = arguments;
        _detecter = detecter;
        _lireMedical = lireMedical;
        _nomServeur = nomServeur ?? (() => null);
        _adresseServeur = adresseServeur ?? (() => null);
        _fabrique = fabrique;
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
        CopierCode = new CommandeSimple(() =>
        {
            if (!string.IsNullOrEmpty(CodeAffiche))
            {
                Clipboard.SetText(CodeAffiche);
            }
        });
        ContinuerSansRelier = new CommandeSimple(() =>
        {
            Message = Textes.Lire("relier.plus_tard");
            Application.Current?.Windows.OfType<FenetreInstallation>().FirstOrDefault()?.Close();
        });
        ChercherServeur = new CommandeSimple(() => _ = ChercherServeurAsync());
        CorrigerRole = new CommandeSimple(() => ChoixManuel = true);
        ChoisirRole = new CommandeRole(r =>
        {
            Role = r;
            ChoixManuel = false;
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
            fabrique);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ICommand Continuer { get; }

    public ICommand CorrigerRole { get; }

    public ICommand ConfirmerHeure { get; }

    public ICommand ServeurTravailOui { get; }

    public ICommand ServeurTravailNon { get; }

    public ICommand IgnorerSauvegarde { get; }

    public ICommand CopierCode { get; }

    public ICommand ContinuerSansRelier { get; }

    public ICommand ChercherServeur { get; }

    public ICommand ChoisirRole { get; }

    public IReadOnlyList<ChoixRole> ChoixRoles { get; }

    public string LibelleDetails => Textes.Lire("install.details");

    public int CodeSortie { get; private set; } = 1;

    public string Titre => Textes.Lire("install.titre");

    public string LibelleContinuer => Textes.Lire(_etape >= 3 ? "install.ferme" : "install.continuer");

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

    public string LibelleIgnorerSauvegarde => Textes.Lire("install.sauvegarde.ignorer");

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

    public string LibelleRelier => Textes.Lire("relier.relier");

    public string RappelCode => Textes.Lire("install.code.rappel");

    public string LibelleCopier => Textes.Lire("install.code.copier");

    public string LibelleInstaller => Textes.Lire("install.installer");

    public bool AfficherAvertissement => _etape == 0;

    public bool AfficherRole => _etape == 1;

    public bool AfficherInfos => _etape == 2;

    public bool AfficherResultat => _etape >= 3;

    public bool AfficherCodeServeur => AfficherResultat && Role == "serveur" && !string.IsNullOrEmpty(CodeAffiche);

    public bool AfficherRelier => Role is "posteCabinet" or "posteADistance" && _etape == 3;

    public bool AfficherAdresse => Role == "posteADistance" || _detection?.DemandeExplicite == true;

    public bool AfficherNomCabinet => Role is "serveur" or "posteUnique";

    public bool AfficherHeure => Role is "serveur" or "posteUnique";

    public bool AfficherServeurTravail => Role == "serveur";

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
        }
    }

    public bool? ServeurAussiTravail
    {
        get => _serveurTravail;
        private set
        {
            _serveurTravail = value;
            OnPropertyChanged();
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
        }
    }

    public bool AfficherChoixManuel => ChoixManuel || _detection?.DemandeExplicite == true;

    public string Message
    {
        get => _message;
        private set
        {
            _message = value;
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
            OnPropertyChanged(nameof(AfficherCodeServeur));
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
        }
        else
        {
            Role = _detection.Role ?? "";
            Message = TexteRole(Role);
        }
    }

    private async Task AvancerAsync()
    {
        if (_etape == 0)
        {
            if (!Compris)
            {
                return;
            }

            _etape = 1;
            await Task.Run(DetecterRole).ConfigureAwait(true);
        }
        else if (_etape == 1)
        {
            if (string.IsNullOrWhiteSpace(Role))
            {
                return;
            }

            _etape = 2;
            Message = Textes.Lire("install.nom_poste");
        }
        else if (_etape == 2)
        {
            if (!NomPosteValide)
            {
                Message = Textes.Lire("install.nom_poste.a_corriger");
                return;
            }

            if (AfficherNomCabinet && string.IsNullOrWhiteSpace(NomCabinet))
            {
                Message = Textes.Lire("install.nom_cabinet.manquant");
                return;
            }

            if (AfficherHeure && !HeureConfirmee)
            {
                Message = LibelleHeure;
                return;
            }

            if (AfficherServeurTravail && ServeurAussiTravail is null)
            {
                Message = LibelleServeurTravail;
                return;
            }

            Message = Textes.Lire("install.en_cours");
            await Task.Run(Installer).ConfigureAwait(true);
            _etape = 3;
        }
        else if (_etape == 3 && AfficherRelier && !string.IsNullOrWhiteSpace(CodeSaisi))
        {
            await Task.Run(() => Relier(CodeSaisi)).ConfigureAwait(true);
            _etape = 4;
        }
        else
        {
            Application.Current?.Windows.OfType<FenetreInstallation>().FirstOrDefault()?.Close();
        }

        RafraichirEtape();
    }

    private bool PeutAvancer() => _etape != 0 || Compris;

    private bool Installer()
    {
        if (_fabrique is null)
        {
            CodeSortie = 0;
            ResumeVerification = Textes.Lire("verif.titre_ok");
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
        var resultat = _fabrique.Installation.Executer(demande);
        AfficherVerification(resultat);
        if (resultat.Ok && resultat.CodeCabinet is not null && Role == "serveur")
        {
            CodeAffiche = resultat.CodeCabinet;
            Message = string.Format(Textes.Lire("install.code_cabinet"), resultat.CodeCabinet);
        }

        CodeSortie = resultat.Ok ? 0 : 1;
        return resultat.Ok;
    }

    private async Task ChercherServeurAsync()
    {
        Message = Role == "posteADistance"
            ? Textes.Lire("relier.distance")
            : Textes.Lire("relier.recherche");
        await Task.Run(DetecterRole).ConfigureAwait(true);
        if (!string.IsNullOrWhiteSpace(Adresse))
        {
            Message = string.Format(
                Role == "posteADistance" ? Textes.Lire("relier.distance.trouve") : Textes.Lire("relier.trouve"),
                Adresse);
        }
        else
        {
            Message = Role == "posteADistance"
                ? Textes.Lire("relier.distance.introuvable")
                : Textes.Lire("relier.introuvable");
        }
    }

    private bool Relier(string code)
    {
        if (_fabrique is null)
        {
            Message = Textes.Lire("relier.reussi");
            return true;
        }

        var hote = string.IsNullOrWhiteSpace(Adresse) ? _adresseServeur() : Adresse;
        if (string.IsNullOrWhiteSpace(hote))
        {
            Message = Textes.Lire("relier.introuvable");
            return false;
        }

        var (ok, motif) = _fabrique.Relieur.RelierAsync(
            Vigie.Core.Stockage.MagasinVigie.RacineParDefaut,
            hote,
            code,
            NomPoste,
            Role).GetAwaiter().GetResult();
        Message = ok
            ? Textes.Lire("relier.reussi")
            : motif switch
            {
                "fenetreFermee" => Textes.Lire("relier.fenetre_fermee"),
                "essaisEpuises" => Textes.Lire("relier.essais_epuises"),
                _ => Textes.Lire("relier.code_faux"),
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

        var lignes = resultat.Verification.Points
            .Where(p => p.Niveau != Vigie.Core.Niveau.SansObjet)
            .Select(p => Textes.Existe(p.Cle) ? Textes.Lire(p.Cle) : p.Cle)
            .ToArray();
        ResumeVerification = (resultat.Ok ? Textes.Lire("verif.titre_ok") : Textes.Lire("verif.titre_probleme"))
            + Environment.NewLine
            + string.Join(Environment.NewLine, lignes);
        Details = Textes.Lire("verif.details.technique");
        Message = resultat.Ok ? Textes.Lire("verif.titre_ok") : Textes.Lire("verif.titre_probleme");
    }

    public void AppliquerVerificationPourEssai(ResultatInstallation resultat) => AfficherVerification(resultat);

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
        OnPropertyChanged(nameof(LibelleContinuer));
        OnPropertyChanged(nameof(AfficherCodeServeur));
        (Continuer as CommandeSimple)?.Rafraichir();
    }

    private void OnPropertyChanged([CallerMemberName] string? nom = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}

public sealed class ChoixRole
{
    public ChoixRole(string role, string libelle)
    {
        Role = role;
        Libelle = libelle;
    }

    public string Role { get; }

    public string Libelle { get; }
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

    public void Rafraichir() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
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
