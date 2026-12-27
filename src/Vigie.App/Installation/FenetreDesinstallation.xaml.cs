using System.Windows;
using System.Windows.Media;

namespace Vigie.App.Installation;

public partial class FenetreDesinstallation : Window
{
    private readonly FenetreDesinstallationVueModele _modele;

    public FenetreDesinstallation(FenetreDesinstallationVueModele modele)
    {
        InitializeComponent();
        _modele = modele;
        DataContext = modele;
        Closed += (_, _) => CodeSortie = _modele.CodeSortie == 1 && string.IsNullOrEmpty(_modele.CompteRendu)
            ? 1
            : _modele.CodeSortie;
    }

    public int CodeSortie { get; private set; } = 1;

    private void Annuler_Click(object sender, RoutedEventArgs e)
    {
        CodeSortie = 1;
        Close();
    }

    private void Carte_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        Carte.Clip = new RectangleGeometry(new Rect(Carte.RenderSize), 8, 8);
    }
}
