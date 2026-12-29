using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Vigie.App.Services;
using Vigie.Core;
using Vigie.Texts;

namespace Vigie.App.Presentation;

public sealed class FenetrePrincipaleVueModele : INotifyPropertyChanged
{
    private object? _contenu;
    private RubriqueId _rubriqueActive = RubriqueId.Accueil;
    private string _titreFenetre = "";
    private string _messageServiceAbsent = "";
    private bool _serviceAbsent;
    private string _messageServeurInjoignable = "";
    private bool _serveurInjoignable;

    private readonly ILecteurEtatLocal _lecteur;
    private readonly IIdentiteFabricationVigie _identite;

    public FenetrePrincipaleVueModele(
        ILecteurEtatLocal lecteur,
        IIdentiteFabricationVigie? identite = null)
    {
        _lecteur = lecteur;
        _identite = identite ?? IdentiteFabricationVigie.Production;
        Navigation =
        [
            new ElementNavigation(RubriqueId.Accueil, "rubrique.accueil"),
            new ElementNavigation(RubriqueId.Postes, "rubrique.postes"),
            new ElementNavigation(RubriqueId.Diagnostic, "rubrique.diagnostic"),
            new ElementNavigation(RubriqueId.Aide, "rubrique.aide"),
            new ElementNavigation(RubriqueId.Parametres, "rubrique.parametres"),
            new ElementNavigation(RubriqueId.APropos, "rubrique.a_propos"),
        ];

        Etat = lecteur.Lire();
        AppliquerEtat(Etat);
        Selectionner(RubriqueId.Accueil);
    }

    public EtatLocalLu Etat { get; private set; }

    public ObservableCollection<ElementNavigation> Navigation { get; }

    public string LibelleFermer => Textes.Lire("app.fermer");

    public string TitreFenetre
    {
        get => _titreFenetre;
        private set
        {
            if (_titreFenetre == value)
            {
                return;
            }

            _titreFenetre = value;
            OnPropertyChanged();
        }
    }

    public bool ServiceAbsent
    {
        get => _serviceAbsent;
        private set
        {
            if (_serviceAbsent == value)
            {
                return;
            }

            _serviceAbsent = value;
            OnPropertyChanged();
        }
    }

    public string MessageServiceAbsent
    {
        get => _messageServiceAbsent;
        private set
        {
            if (_messageServiceAbsent == value)
            {
                return;
            }

            _messageServiceAbsent = value;
            OnPropertyChanged();
        }
    }

    public bool ServeurInjoignable
    {
        get => _serveurInjoignable;
        private set
        {
            if (_serveurInjoignable == value)
            {
                return;
            }

            _serveurInjoignable = value;
            OnPropertyChanged();
        }
    }

    public string MessageServeurInjoignable
    {
        get => _messageServeurInjoignable;
        private set
        {
            if (_messageServeurInjoignable == value)
            {
                return;
            }

            _messageServeurInjoignable = value;
            OnPropertyChanged();
        }
    }

    public object? Contenu
    {
        get => _contenu;
        private set
        {
            if (ReferenceEquals(_contenu, value))
            {
                return;
            }

            _contenu = value;
            OnPropertyChanged();
        }
    }

    public RubriqueId RubriqueActive
    {
        get => _rubriqueActive;
        private set
        {
            if (_rubriqueActive == value)
            {
                return;
            }

            _rubriqueActive = value;
            OnPropertyChanged();
        }
    }

    public PostesCabinetVueModele Postes { get; private set; } = null!;

    public RubriqueSqueletteVueModele Accueil { get; private set; } = null!;

    public RubriqueSqueletteVueModele Diagnostic { get; private set; } = null!;

    public RubriqueSqueletteVueModele Aide { get; private set; } = null!;

    public RubriqueSqueletteVueModele Parametres { get; private set; } = null!;

    public RubriqueSqueletteVueModele APropos { get; private set; } = null!;

    /// <summary>
    /// Clés Texts utilisées par la fenêtre (pour le test d'absence de clé manquante).
    /// </summary>
    public static IReadOnlyList<string> ClesTextsUtilisees { get; } =
    [
        "rubrique.accueil",
        "rubrique.postes",
        "rubrique.diagnostic",
        "rubrique.aide",
        "rubrique.parametres",
        "rubrique.a_propos",
        "fenetre.titre",
        "fenetre.titre_sans_cabinet",
        "fenetre.service_absent",
        "postes.serveur_ne_repond_pas",
        "postes.mention.distance",
        "presence.allume",
        "presence.veille",
        "presence.eteint",
        "presence.injoignable",
        "postes.seul",
        "postes.colonne.poste",
        "postes.colonne.etat",
        "postes.colonne.session",
        "postes.colonne.vu",
        "postes.session.oui",
        "postes.session.non",
        "postes.vu.inconnu",
        "bouton.verifier_tout_cabinet",
        "bouton.verifier_ce_poste",
        "bouton.reveiller_ce_poste",
        "bouton.distant_allumer_sur_place",
        "accueil.squelette",
        "diagnostic.squelette",
        "aide.squelette",
        "parametres.squelette",
        "a_propos.version",
        "a_propos.editeur",
        "a_propos.contact",
        "a_propos.depot",
        "commun.independance",
        "commun.avertissement",
        "verif.version_test",
    ];

    public void Selectionner(RubriqueId rubrique)
    {
        if (rubrique == RubriqueId.Postes)
        {
            Etat = _lecteur.Lire();
            AppliquerEtat(Etat);
        }

        RubriqueActive = rubrique;
        foreach (var element in Navigation)
        {
            element.EstSelectionne = element.Id == rubrique;
        }

        Contenu = rubrique switch
        {
            RubriqueId.Accueil => Accueil,
            RubriqueId.Postes => Postes,
            RubriqueId.Diagnostic => Diagnostic,
            RubriqueId.Aide => Aide,
            RubriqueId.Parametres => Parametres,
            RubriqueId.APropos => APropos,
            _ => Accueil,
        };
    }

    private void AppliquerEtat(EtatLocalLu etat)
    {
        var nomPoste = string.IsNullOrWhiteSpace(etat.NomPoste) ? Environment.MachineName : etat.NomPoste;
        TitreFenetre = FormatageTitreFenetre.Formater(etat.NomCabinet, nomPoste);
        ServiceAbsent = !etat.ServiceJoignable;
        MessageServiceAbsent = ServiceAbsent ? Textes.Lire("fenetre.service_absent") : "";
        ServeurInjoignable = etat.ServiceJoignable && !etat.ServeurJoignable
            && etat.Role is "posteCabinet" or "posteADistance";
        MessageServeurInjoignable = ServeurInjoignable
            ? Textes.Lire("postes.serveur_ne_repond_pas")
            : "";

        Accueil = new RubriqueSqueletteVueModele(
            "rubrique.accueil",
            "accueil.squelette",
            "bouton.verifier_tout_cabinet");
        Diagnostic = new RubriqueSqueletteVueModele(
            "rubrique.diagnostic",
            "diagnostic.squelette",
            "bouton.verifier_ce_poste");
        Aide = new RubriqueSqueletteVueModele("rubrique.aide", "aide.squelette");
        Parametres = new RubriqueSqueletteVueModele("rubrique.parametres", "parametres.squelette");
        APropos = new RubriqueSqueletteVueModele(
            "rubrique.a_propos",
            "a_propos.version",
            messageComplet: ConstruireMessageAPropos());
        Postes = new PostesCabinetVueModele(etat);
    }

    private string ConstruireMessageAPropos()
    {
        var lignes = new List<string>
        {
            string.Format(CultureInfo.CurrentCulture, Textes.Lire("a_propos.version"), _identite.Version),
        };
        if (_identite.EstVersionDeTest)
        {
            lignes.Add(Textes.Lire("verif.version_test"));
        }

        lignes.Add(Textes.Lire("a_propos.editeur"));
        lignes.Add(Textes.Lire("a_propos.contact"));
        lignes.Add(Textes.Lire("a_propos.depot"));
        lignes.Add(Textes.Lire("commun.independance"));
        lignes.Add(Textes.Lire("commun.avertissement"));
        return string.Join(Environment.NewLine, lignes);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? nom = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
