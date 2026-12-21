namespace Vigie.Core.Budget;

/// <summary>
/// Instantané collecté avant évaluation. L’icône absente n’est pas une erreur.
/// </summary>
public sealed class FaitsBudget
{
    public FaitsBudget(
        DateTimeOffset horodatage,
        FaitsProcessusBudget? service,
        FaitsProcessusBudget? icone,
        bool iconePresente,
        long disqueDonneesOctets,
        int processeursLogiques,
        bool accesServiceRefuse = false,
        bool processusApplicationPresent = false)
    {
        Horodatage = horodatage;
        Service = service;
        Icone = icone;
        IconePresente = iconePresente;
        DisqueDonneesOctets = disqueDonneesOctets;
        ProcesseursLogiques = processeursLogiques;
        AccesServiceRefuse = accesServiceRefuse;
        ProcessusApplicationPresent = processusApplicationPresent;
    }

    public DateTimeOffset Horodatage { get; }

    public FaitsProcessusBudget? Service { get; }

    public FaitsProcessusBudget? Icone { get; }

    public bool IconePresente { get; }

    public long DisqueDonneesOctets { get; }

    public int ProcesseursLogiques { get; }

    public bool AccesServiceRefuse { get; }

    public bool ProcessusApplicationPresent { get; }
}
