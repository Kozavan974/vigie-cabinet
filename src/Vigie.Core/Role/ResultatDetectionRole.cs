namespace Vigie.Core.Role;

public sealed class ResultatDetectionRole
{
    public string? Role { get; init; }

    public bool DemandeExplicite { get; init; }

    public int Etape { get; init; }

    public static ResultatDetectionRole RoleTrouve(string role, int etape) => new()
    {
        Role = role,
        DemandeExplicite = false,
        Etape = etape,
    };

    public static ResultatDetectionRole Demander(int etape) => new()
    {
        Role = null,
        DemandeExplicite = true,
        Etape = etape,
    };
}
