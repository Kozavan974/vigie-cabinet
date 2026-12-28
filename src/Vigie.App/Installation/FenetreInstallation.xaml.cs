using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Vigie.Texts;

namespace Vigie.App.Installation;

public partial class FenetreInstallation : Window
{
    private readonly FenetreInstallationVueModele _modele;

    public FenetreInstallation(FenetreInstallationVueModele modele)
    {
        InitializeComponent();
        _modele = modele;
        DataContext = modele;
        _modele.ChoisirDossier = ChoisirDossierSauvegarde;
        _modele.DemanderFocus += FocaliserChamp;
        _modele.PropertyChanged += Modele_PropertyChanged;
        Closed += (_, _) =>
        {
            _modele.DemanderFocus -= FocaliserChamp;
            _modele.PropertyChanged -= Modele_PropertyChanged;
            CodeSortie = _modele.CodeSortie;
        };
    }

    public int CodeSortie { get; private set; } = 1;

    private void Modele_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(FenetreInstallationVueModele.CodeVisible))
        {
            return;
        }

        if (_modele.CodeVisible)
        {
            if (!string.IsNullOrEmpty(CodeCabinet.Password))
            {
                _modele.CodeSaisi = CodeCabinet.Password;
            }
        }
        else
        {
            CodeCabinet.Password = _modele.CodeSaisi;
        }
    }

    private void CodeCabinet_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox boite && !_modele.CodeVisible)
        {
            _modele.CodeSaisi = boite.Password;
        }
    }

    private void Carte_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        Carte.Clip = new RectangleGeometry(new Rect(Carte.RenderSize), 8, 8);
    }

    private string? ChoisirDossierSauvegarde()
    {
        var dialogue = new OpenFolderDialog
        {
            Title = Textes.Lire("install.sauvegarde.parcourir"),
            Multiselect = false,
        };
        if (!string.IsNullOrWhiteSpace(_modele.DossierSauvegarde))
        {
            dialogue.InitialDirectory = _modele.DossierSauvegarde;
        }

        return dialogue.ShowDialog(this) == true ? dialogue.FolderName : null;
    }

    private void FocaliserChamp(string champ)
    {
        Dispatcher.BeginInvoke(() =>
        {
            switch (champ)
            {
                case "compris":
                    CaseCompris.Focus();
                    break;
                case "role":
                    ListeRoles.Focus();
                    break;
                case "nomCabinet":
                    ChampNomCabinet.Focus();
                    ChampNomCabinet.BringIntoView();
                    break;
                case "nomPoste":
                    ChampNomPoste.Focus();
                    ChampNomPoste.BringIntoView();
                    break;
                case "heure":
                    CaseHeure.Focus();
                    CaseHeure.BringIntoView();
                    break;
                case "serveurTravail":
                    ChoixServeurTravailOui.Focus();
                    ChoixServeurTravailOui.BringIntoView();
                    break;
                case "adresse":
                    if (ChampAdresseRelier.IsVisible)
                    {
                        ChampAdresseRelier.Focus();
                        ChampAdresseRelier.BringIntoView();
                    }
                    else
                    {
                        ChampAdresse.Focus();
                        ChampAdresse.BringIntoView();
                    }

                    break;
                case "code":
                    if (_modele.CodeVisible)
                    {
                        ChampCodeClair.Focus();
                        ChampCodeClair.BringIntoView();
                    }
                    else
                    {
                        CodeCabinet.Focus();
                        CodeCabinet.BringIntoView();
                    }

                    break;
            }

            BandeauBlocage.BringIntoView();
        });
    }
}
