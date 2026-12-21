namespace Vigie.Core.Budget;

/// <summary>
/// Relevé évalué, immuable. Destiné au journal, au canal et au labo.
/// </summary>
public sealed class ReleveBudget
{
    public ReleveBudget(
        DateTimeOffset horodatage,
        string methodeMemoire,
        FaitsProcessusBudget? service,
        FaitsProcessusBudget? icone,
        bool iconePresente,
        long disqueDonneesOctets,
        double? processeurPourcent,
        string etatMemoireService,
        string etatMemoireIcone,
        string etatDisque,
        string etatProcesseur,
        bool accesServiceRefuse,
        bool processusApplicationPresent,
        int? pidService,
        int? pidIcone,
        TimeSpan? tempsProcesseurService,
        TimeSpan? tempsProcesseurIcone)
    {
        Horodatage = horodatage;
        MethodeMemoire = methodeMemoire;
        Service = service;
        Icone = icone;
        IconePresente = iconePresente;
        DisqueDonneesOctets = disqueDonneesOctets;
        ProcesseurPourcent = processeurPourcent;
        EtatMemoireService = etatMemoireService;
        EtatMemoireIcone = etatMemoireIcone;
        EtatDisque = etatDisque;
        EtatProcesseur = etatProcesseur;
        AccesServiceRefuse = accesServiceRefuse;
        ProcessusApplicationPresent = processusApplicationPresent;
        PidService = pidService;
        PidIcone = pidIcone;
        TempsProcesseurService = tempsProcesseurService;
        TempsProcesseurIcone = tempsProcesseurIcone;
    }

    public DateTimeOffset Horodatage { get; }

    public string MethodeMemoire { get; }

    public FaitsProcessusBudget? Service { get; }

    public FaitsProcessusBudget? Icone { get; }

    public bool IconePresente { get; }

    public long DisqueDonneesOctets { get; }

    public double? ProcesseurPourcent { get; }

    public string EtatMemoireService { get; }

    public string EtatMemoireIcone { get; }

    public string EtatDisque { get; }

    public string EtatProcesseur { get; }

    public bool AccesServiceRefuse { get; }

    public bool ProcessusApplicationPresent { get; }

    public int? PidService { get; }

    public int? PidIcone { get; }

    public TimeSpan? TempsProcesseurService { get; }

    public TimeSpan? TempsProcesseurIcone { get; }

    public bool AUnDepassement =>
        EtatMemoireService is EtatIndicateurBudget.Depasse
        || EtatMemoireIcone is EtatIndicateurBudget.Depasse
        || EtatDisque is EtatIndicateurBudget.Alerte or EtatIndicateurBudget.Depasse
        || EtatProcesseur is EtatIndicateurBudget.Depasse;

    public double? MemoireServiceMo =>
        Service is { LectureReussie: true } s ? s.MemoireBudgetOctets / (double)Stockage.LimitesStockage.OctetsParMo : null;

    public double? MemoireIconeMo =>
        Icone is { LectureReussie: true } i ? i.MemoireBudgetOctets / (double)Stockage.LimitesStockage.OctetsParMo : null;

    public double DisqueDonneesMo => DisqueDonneesOctets / (double)Stockage.LimitesStockage.OctetsParMo;
}
