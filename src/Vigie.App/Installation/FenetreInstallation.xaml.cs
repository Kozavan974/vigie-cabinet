using System.Windows;
using System.Windows.Controls;

namespace Vigie.App.Installation;

public partial class FenetreInstallation : Window
{
    private readonly FenetreInstallationVueModele _modele;

    public FenetreInstallation(FenetreInstallationVueModele modele)
    {
        InitializeComponent();
        _modele = modele;
        DataContext = modele;
        Closed += (_, _) => CodeSortie = _modele.CodeSortie;
    }

    public int CodeSortie { get; private set; } = 1;

    private void CodeCabinet_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox boite)
        {
            _modele.CodeSaisi = boite.Password;
        }
    }
}
