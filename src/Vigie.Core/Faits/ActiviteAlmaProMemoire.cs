namespace Vigie.Core.Faits;

public sealed class ActiviteAlmaProMemoire : IActiviteAlmaPro
{
    private readonly HashSet<DateOnly> _jours = [];

    public DateOnly? DebutHistorique { get; set; }

    public int JoursOuvertureObserves => _jours.Count;

    public void AjouterJour(DateOnly jour)
    {
        _jours.Add(jour);
        DebutHistorique ??= jour;
    }

    public int CompterJoursOuverture(DateOnly depuisExclu, DateOnly jusquInclus)
    {
        var n = 0;
        foreach (var jour in _jours)
        {
            if (jour > depuisExclu && jour <= jusquInclus)
            {
                n++;
            }
        }

        return n;
    }
}

public sealed class ActiviteAlmaProDepuisMagasin : IActiviteAlmaPro
{
    private readonly Stockage.MagasinJoursOuverture _magasin;

    public ActiviteAlmaProDepuisMagasin(Stockage.MagasinJoursOuverture magasin)
    {
        _magasin = magasin;
    }

    public DateOnly? DebutHistorique => _magasin.DebutHistorique;

    public int JoursOuvertureObserves => _magasin.JoursOuvertureObserves;

    public int CompterJoursOuverture(DateOnly depuisExclu, DateOnly jusquInclus) =>
        _magasin.CompterJoursOuverture(depuisExclu, jusquInclus);
}
