using System.Windows;
using System.Windows.Controls;
using Vigie.App.Presentation;
using Vigie.App.Services;

namespace Vigie.App;

public partial class MainWindow : Window
{
    private readonly FenetrePrincipaleVueModele _modele;

    public MainWindow()
        : this(new LecteurEtatCanal())
    {
    }

    public MainWindow(ILecteurEtatLocal lecteur)
    {
        InitializeComponent();
        _modele = new FenetrePrincipaleVueModele(lecteur);
        DataContext = _modele;
    }

    private void Navigation_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: RubriqueId id })
        {
            _modele.Selectionner(id);
        }
    }
}
