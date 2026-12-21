namespace Vigie.App.Presentation;

/// <summary>
/// Catégorie visuelle d'un état de présence ou de diagnostic.
/// « En veille » n'utilise jamais <see cref="ASurveiller"/>.
/// </summary>
public enum CategorieVisuelle
{
    EnOrdre,
    Veille,
    Eteint,
    Probleme,
    ASurveiller,
}
