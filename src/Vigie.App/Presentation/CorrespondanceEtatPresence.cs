using Vigie.Texts;

namespace Vigie.App.Presentation;

/// <summary>
/// Correspondance entre l'état canal (<c>allume</c>, <c>veille</c>…) et l'affichage.
/// </summary>
public static class CorrespondanceEtatPresence
{
    public static (string Libelle, CategorieVisuelle Categorie) Pour(string? etatCanal)
    {
        return etatCanal switch
        {
            "allume" => (Textes.Lire("presence.allume"), CategorieVisuelle.EnOrdre),
            "veille" => (Textes.Lire("presence.veille"), CategorieVisuelle.Veille),
            "eteint" => (Textes.Lire("presence.eteint"), CategorieVisuelle.Eteint),
            "injoignable" => (Textes.Lire("presence.injoignable"), CategorieVisuelle.Probleme),
            _ => (Textes.Lire("presence.injoignable"), CategorieVisuelle.Probleme),
        };
    }
}
