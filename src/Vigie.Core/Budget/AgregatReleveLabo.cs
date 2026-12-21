using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vigie.Core.Budget;

/// <summary>
/// Min, moyenne et max d’une session de relevé labo. Aucun secret.
/// </summary>
public sealed class AgregatReleveLabo
{
    private static readonly JsonSerializerOptions OptionsJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public AgregatReleveLabo(
        DateTimeOffset debut,
        DateTimeOffset fin,
        int nombreReleves,
        string methodeMemoire,
        StatistiqueValeur memoireServiceMo,
        StatistiqueValeur? memoireIconeMo,
        StatistiqueValeur processeurPourcent,
        StatistiqueValeur disqueDonneesMo,
        double partSousBudgetService,
        double? partSousBudgetIcone,
        bool processusApplicationPresent,
        IReadOnlyList<string> processusApplication)
    {
        Debut = debut;
        Fin = fin;
        NombreReleves = nombreReleves;
        MethodeMemoire = methodeMemoire;
        MemoireServiceMo = memoireServiceMo;
        MemoireIconeMo = memoireIconeMo;
        ProcesseurPourcent = processeurPourcent;
        DisqueDonneesMo = disqueDonneesMo;
        PartSousBudgetService = partSousBudgetService;
        PartSousBudgetIcone = partSousBudgetIcone;
        ProcessusApplicationPresent = processusApplicationPresent;
        ProcessusApplication = processusApplication;
    }

    public DateTimeOffset Debut { get; }

    public DateTimeOffset Fin { get; }

    public int NombreReleves { get; }

    public string MethodeMemoire { get; }

    public StatistiqueValeur MemoireServiceMo { get; }

    public StatistiqueValeur? MemoireIconeMo { get; }

    public StatistiqueValeur ProcesseurPourcent { get; }

    public StatistiqueValeur DisqueDonneesMo { get; }

    public double PartSousBudgetService { get; }

    public double? PartSousBudgetIcone { get; }

    public bool ProcessusApplicationPresent { get; }

    public IReadOnlyList<string> ProcessusApplication { get; }

    public static AgregatReleveLabo Calculer(IReadOnlyList<ReleveBudget> releves)
    {
        ArgumentNullException.ThrowIfNull(releves);
        if (releves.Count == 0)
        {
            throw new ArgumentException("Aucun releve.", nameof(releves));
        }

        var methode = releves.Select(r => r.MethodeMemoire).Distinct(StringComparer.Ordinal).Count() == 1
            ? releves[0].MethodeMemoire
            : "mixte";

        var service = releves.Where(r => r.MemoireServiceMo is not null).Select(r => r.MemoireServiceMo!.Value).ToList();
        var icone = releves.Where(r => r.MemoireIconeMo is not null).Select(r => r.MemoireIconeMo!.Value).ToList();
        var cpu = releves.Where(r => r.ProcesseurPourcent is not null).Select(r => r.ProcesseurPourcent!.Value).ToList();
        var disque = releves.Select(r => r.DisqueDonneesMo).ToList();
        var sousService = service.Count == 0
            ? 0
            : service.Count(v => v < 40) / (double)service.Count;
        double? sousIcone = icone.Count == 0 ? null : icone.Count(v => v < 25) / (double)icone.Count;
        var appPresent = releves.Any(r => r.ProcessusApplicationPresent);

        return new AgregatReleveLabo(
            releves[0].Horodatage,
            releves[^1].Horodatage,
            releves.Count,
            methode,
            StatistiqueValeur.Depuis(service),
            icone.Count == 0 ? null : StatistiqueValeur.Depuis(icone),
            StatistiqueValeur.Depuis(cpu),
            StatistiqueValeur.Depuis(disque),
            sousService,
            sousIcone,
            appPresent,
            appPresent ? ["Vigie.App"] : []);
    }

    public string VersJson()
    {
        var charge = new Dictionary<string, object?>
        {
            ["debut"] = Debut,
            ["fin"] = Fin,
            ["nombreReleves"] = NombreReleves,
            ["methodeMemoire"] = MethodeMemoire,
            ["memoireServiceMo"] = MemoireServiceMo.VersDictionnaire(),
            ["memoireIconeMo"] = MemoireIconeMo?.VersDictionnaire(),
            ["processeurPourcent"] = ProcesseurPourcent.VersDictionnaire(),
            ["disqueDonneesMo"] = DisqueDonneesMo.VersDictionnaire(),
            ["partSousBudgetService"] = PartSousBudgetService,
            ["partSousBudgetIcone"] = PartSousBudgetIcone,
            ["processusApplicationPresent"] = ProcessusApplicationPresent,
            ["processusApplication"] = ProcessusApplication,
        };
        return JsonSerializer.Serialize(charge, OptionsJson);
    }
}

public sealed class StatistiqueValeur
{
    public StatistiqueValeur(double? min, double? moyenne, double? max, int nombre)
    {
        Min = min;
        Moyenne = moyenne;
        Max = max;
        Nombre = nombre;
    }

    public double? Min { get; }

    public double? Moyenne { get; }

    public double? Max { get; }

    public int Nombre { get; }

    public static StatistiqueValeur Depuis(IReadOnlyList<double> valeurs)
    {
        if (valeurs.Count == 0)
        {
            return new StatistiqueValeur(null, null, null, 0);
        }

        return new StatistiqueValeur(valeurs.Min(), valeurs.Average(), valeurs.Max(), valeurs.Count);
    }

    public Dictionary<string, object?> VersDictionnaire() => new()
    {
        ["min"] = Min,
        ["moyenne"] = Moyenne,
        ["max"] = Max,
        ["nombre"] = Nombre,
    };
}
