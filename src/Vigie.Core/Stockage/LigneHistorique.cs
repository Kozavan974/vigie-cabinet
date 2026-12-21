using System.Text.Json;

namespace Vigie.Core.Stockage;

public sealed class LigneHistorique
{
    public DateTimeOffset Heure { get; set; }

    public string NomPoste { get; set; } = "";

    public string? CompteWindows { get; set; }

    public string? OrigineNomPoste { get; set; }

    public string? Cible { get; set; }

    public string Genre { get; set; } = "";

    public string Action { get; set; } = "";

    public string Resultat { get; set; } = "";

    public bool Annulee { get; set; }

    public JsonElement? EtatAvant { get; set; }

    public string? Raison { get; set; }

    public static readonly HashSet<string> Genres = new(StringComparer.Ordinal)
    {
        "reparation", "annulation", "verification", "reglage", "extinction",
        "alerte", "protection", "tache", "miseAJour", "fichier", "role",
        "appairage", "service", "rapport",
    };

    public static readonly HashSet<string> Resultats = new(StringComparer.Ordinal)
    {
        "fait", "echec", "refuse", "annule", "sansEffet",
    };

    public bool EstValide() =>
        !string.IsNullOrWhiteSpace(NomPoste)
        && Genres.Contains(Genre)
        && Resultats.Contains(Resultat)
        && !string.IsNullOrWhiteSpace(Action);
}
