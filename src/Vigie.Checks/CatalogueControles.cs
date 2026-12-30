using Vigie.Core;

namespace Vigie.Checks;

/// <summary>
/// Catalogue des contrôles métier. Vide au jalon J2.2 : les contrôles
/// du lot A arrivent en J2.3.
/// </summary>
public static class CatalogueControles
{
    public static IReadOnlyList<IControle> Tous { get; } = [];
}
