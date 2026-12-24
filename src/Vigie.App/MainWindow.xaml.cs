using System.Windows;
using System.Windows.Controls;
using Vigie.App.Presentation;
using Vigie.App.Services;

namespace Vigie.App;

public partial class MainWindow : Window
{
    private readonly FenetrePrincipaleVueModele _modele;
    private readonly ILecteurEtatLocal _lecteur;

    public MainWindow()
        : this(new LecteurEtatCanal())
    {
    }

    public MainWindow(ILecteurEtatLocal lecteur)
    {
        InitializeComponent();
        _lecteur = lecteur;
        _modele = new FenetrePrincipaleVueModele(lecteur);
        DataContext = _modele;
        Closed += (_, _) =>
        {
            if (_lecteur is IDisposable disposable)
            {
                disposable.Dispose();
            }
        };
    }

    private void Navigation_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: RubriqueId id })
        {
            _modele.Selectionner(id);
        }
    }

    private void Fermer_Click(object sender, RoutedEventArgs e) => Close();
}
