using System.Windows;
using System.Windows.Controls;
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
        Closed += (_, _) =>
        {
            _modele.DemanderFocus -= FocaliserChamp;
            CodeSortie = _modele.CodeSortie;
        };
    }

    public int CodeSortie { get; private set; } = 1;

    private void CodeCabinet_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox boite)
        {
            _modele.CodeSaisi = boite.Password;
        }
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
                    CodeCabinet.Focus();
                    CodeCabinet.BringIntoView();
                    break;
            }

            BandeauBlocage.BringIntoView();
        });
    }
}
