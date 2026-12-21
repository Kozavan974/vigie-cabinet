using Vigie.Texts;

namespace Vigie.App.Presentation;

/// <summary>
/// Titre de fenêtre : nom du cabinet et du poste, jamais le code cabinet.
/// </summary>
public static class FormatageTitreFenetre
{
    public static string Formater(string? nomCabinet, string? nomPoste)
    {
        var poste = string.IsNullOrWhiteSpace(nomPoste) ? "" : nomPoste.Trim();
        var cabinet = string.IsNullOrWhiteSpace(nomCabinet) ? "" : nomCabinet.Trim();

        if (cabinet.Length == 0)
        {
            return Remplacer(Textes.Lire("fenetre.titre_sans_cabinet"), poste, cabinet);
        }

        return Remplacer(Textes.Lire("fenetre.titre"), poste, cabinet);
    }

    private static string Remplacer(string modele, string nomPoste, string nomCabinet) =>
        modele
            .Replace("{nomPoste}", nomPoste, StringComparison.Ordinal)
            .Replace("{nomCabinet}", nomCabinet, StringComparison.Ordinal);
}
