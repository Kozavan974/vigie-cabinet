namespace Vigie.Service.Installation;

public sealed class DemandeInstallation
{
    public required string Role { get; init; }

    public required string RoleDetecte { get; init; }

    public string NomCabinet { get; init; } = "";

    public string Fuseau { get; init; } = TimeZoneInfo.Local.Id;

    public string NomPoste { get; init; } = "";

    public string? AdresseServeur { get; init; }

    public string? DossierSauvegardeAlmapro { get; init; }

    public bool? ServeurAussiPosteDeTravail { get; init; }

    public required string DossierProgramme { get; init; }

    public required string RacineDonnees { get; init; }

    public required string CheminService { get; init; }

    public required string CheminTray { get; init; }

    public required string CheminApp { get; init; }

    public bool EstVersionDeTest { get; init; } = true;
}
