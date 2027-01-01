using Vigie.Core.Faits;

namespace Vigie.Checks.Sauvegarde;

internal sealed class SourceFaitsSauvegardeFixe : ISourceFaitsSauvegarde
{
    private readonly FaitsSauvegarde _faits;

    public SourceFaitsSauvegardeFixe(FaitsSauvegarde faits)
    {
        _faits = faits;
    }

    public FaitsSauvegarde Lire() => _faits;
}
