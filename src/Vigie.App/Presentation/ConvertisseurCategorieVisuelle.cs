using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace Vigie.App.Presentation;

public sealed class ConvertisseurCategorieVisuelle : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not CategorieVisuelle categorie)
        {
            return Brushes.Transparent;
        }

        var cle = categorie switch
        {
            CategorieVisuelle.EnOrdre => "BrosseEtatEnOrdre",
            CategorieVisuelle.Veille => "BrosseEtatVeille",
            CategorieVisuelle.Eteint => "BrosseEtatEteint",
            CategorieVisuelle.Probleme => "BrosseEtatProbleme",
            CategorieVisuelle.ASurveiller => "BrosseEtatASurveiller",
            _ => "BrosseEtatEteint",
        };

        if (Application.Current?.TryFindResource(cle) is Brush brosse)
        {
            return brosse;
        }

        return Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
