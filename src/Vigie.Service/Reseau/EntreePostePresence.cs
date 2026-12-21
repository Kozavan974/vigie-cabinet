namespace Vigie.Service.Reseau;

/// <summary>
/// Vue d'un poste pour le hub de présence et <c>postes.lire</c>.
/// </summary>
public sealed class EntreePostePresence
{
    public required string NomPoste { get; set; }

    public string NomWindows { get; set; } = "";

    public required string Role { get; set; }

    public required string Etat { get; set; }

    public DateTimeOffset? DernierContact { get; set; }

    public bool SessionOuverte { get; set; }

    public string? NomSession { get; set; }

    public string? VersionVigie { get; set; }
}
