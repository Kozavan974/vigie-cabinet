using Vigie.Core.Stockage;

namespace Vigie.Core.Budget;

/// <summary>
/// Seuils de la section 3 et décisions de la section 16.
/// Mémoire : privée résidente, repli sur les octets privés commités si besoin.
/// </summary>
public static class LimitesBudget
{
    public static long MemoireServiceOctets { get; } = 40 * LimitesStockage.OctetsParMo;

    public static long MemoireIconeOctets { get; } = 25 * LimitesStockage.OctetsParMo;

    public static long DisqueDonneesOctets { get; } = LimitesStockage.PlafondDonneesOctets;

    public static long DisqueAlerteOctets { get; } =
        LimitesStockage.PlafondDonneesOctets * LimitesStockage.PourcentSeuil / 100;

    public const double ProcesseurReposPourcent = 0.1;

    public static readonly TimeSpan DelaiInitial = TimeSpan.FromMinutes(2);

    public static readonly TimeSpan IntervalleService = TimeSpan.FromMinutes(15);

    public static readonly TimeSpan IntervalleResumeJournal = TimeSpan.FromHours(24);

    public static readonly TimeSpan IntervalleLabo = TimeSpan.FromSeconds(10);
}
