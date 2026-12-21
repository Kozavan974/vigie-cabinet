namespace Vigie.Core.Stockage;

/// <summary>
/// Unités binaires et plafonds de docs/architecture/stockage.md.
/// Les tests peuvent injecter des plafonds réduits ; la production garde ces constantes.
/// </summary>
public sealed class LimitesStockage
{
    public const long OctetsParKo = 1024;
    public const long OctetsParMo = 1_048_576;
    public const long PlafondDonneesOctets = 104_857_600;
    public const int PourcentSeuil = 90;

    public static LimitesStockage Production { get; } = new();

    public long PlafondOctets { get; init; } = PlafondDonneesOctets;

    public long SeuilOctets => PlafondOctets * PourcentSeuil / 100;

    public long TailleMaxEtat { get; init; } = OctetsParMo;

    public long TailleMaxResultat { get; init; } = OctetsParMo;

    public int TailleMaxLigneHistorique { get; init; } = (int)(8 * OctetsParKo);

    public long TailleMaxRegistre { get; init; } = 2 * OctetsParMo;

    public long TailleFichierJournal { get; init; } = OctetsParMo;

    public long PlafondJournaux { get; init; } = 10 * OctetsParMo;

    public int VersionsMaxParCopie { get; init; } = 20;

    public int ConservationHistoriqueMois { get; init; } = 12;

    public int ConservationResultatsJours { get; init; } = 30;
}
