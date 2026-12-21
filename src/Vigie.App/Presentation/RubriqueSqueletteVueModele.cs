using Vigie.Texts;

namespace Vigie.App.Presentation;

public sealed class RubriqueSqueletteVueModele
{
    public RubriqueSqueletteVueModele(
        string cleTitre,
        string cleMessage,
        string? cleBoutonPlein = null,
        string? messageComplet = null)
    {
        Titre = Textes.Lire(cleTitre);
        Message = messageComplet ?? Textes.Lire(cleMessage);
        if (cleBoutonPlein is not null)
        {
            LibelleBoutonPlein = Textes.Lire(cleBoutonPlein);
            AfficherBoutonPlein = true;
        }
    }

    public string Titre { get; }

    public string Message { get; }

    public bool AfficherBoutonPlein { get; }

    public string LibelleBoutonPlein { get; } = "";
}
