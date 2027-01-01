using Vigie.Checks.Sauvegarde;
using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks;

/// <summary>
/// Catalogue des contrôles métier. <see cref="Tous"/> reste vide : le service
/// injecte la liste produite par <see cref="Creer(ISourceFaitsSauvegarde)"/>.
/// </summary>
public static class CatalogueControles
{
    public static IReadOnlyList<IControle> Tous { get; } = [];

    public static IReadOnlyList<IControle> Creer(FaitsSauvegarde faits) =>
        Creer(new SourceFaitsSauvegardeFixe(faits));

    public static IReadOnlyList<IControle> Creer(ISourceFaitsSauvegarde source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return
        [
            new Sav01DerniereSauvegarde(source),
            new Sav02SupportAccessible(source),
            new Sav03EspaceSupport(source),
            new Sav04DossierConnu(source),
            new Sav06EmplacementSauvegarde(source),
            new Sav11ModuleAutonome(source),
        ];
    }
}
