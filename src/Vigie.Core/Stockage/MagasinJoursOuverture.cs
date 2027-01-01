using System.Text.Json;

namespace Vigie.Core.Stockage;

/// <summary>
/// Jours d’ouverture observés localement (AlmaProV4.exe au moins 10 minutes).
/// Fichier borné aux 365 derniers jours, écriture atomique.
/// </summary>
public sealed class MagasinJoursOuverture
{
    public const string NomFichier = "jours-ouverture.json";
    public const int JoursMax = 365;
    public const int SecondesJourOuverture = 600;
    public const int TailleMaxOctets = 65_536;

    private readonly string _chemin;
    private readonly JournalTechnique _journal;
    private readonly object _verrou = new();
    private readonly Dictionary<string, int> _secondes = new(StringComparer.Ordinal);
    private DateOnly? _debut;

    public MagasinJoursOuverture(string racine, JournalTechnique journal)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(racine);
        ArgumentNullException.ThrowIfNull(journal);
        _chemin = Path.Combine(Path.GetFullPath(racine), NomFichier);
        _journal = journal;
        Charger();
    }

    public string Chemin => _chemin;

    public DateOnly? DebutHistorique
    {
        get
        {
            lock (_verrou)
            {
                return _debut;
            }
        }
    }

    public int JoursOuvertureObserves
    {
        get
        {
            lock (_verrou)
            {
                var n = 0;
                foreach (var paire in _secondes)
                {
                    if (paire.Value >= SecondesJourOuverture)
                    {
                        n++;
                    }
                }

                return n;
            }
        }
    }

    public int CompterJoursOuverture(DateOnly depuisExclu, DateOnly jusquInclus)
    {
        lock (_verrou)
        {
            var n = 0;
            foreach (var paire in _secondes)
            {
                if (!DateOnly.TryParse(paire.Key, out var jour))
                {
                    continue;
                }

                if (jour > depuisExclu && jour <= jusquInclus && paire.Value >= SecondesJourOuverture)
                {
                    n++;
                }
            }

            return n;
        }
    }

    public void AjouterSecondes(DateOnly jour, int secondes)
    {
        if (secondes <= 0)
        {
            return;
        }

        lock (_verrou)
        {
            var cle = jour.ToString("yyyy-MM-dd");
            _secondes.TryGetValue(cle, out var actuel);
            var total = actuel + secondes;
            if (total > 86_400)
            {
                total = 86_400;
            }

            _secondes[cle] = total;
            _debut ??= jour;
            Elaguer(jour);
            Enregistrer();
        }
    }

    private void Elaguer(DateOnly aujourdHui)
    {
        var limite = aujourdHui.AddDays(1 - JoursMax);
        var aRetirer = new List<string>();
        foreach (var cle in _secondes.Keys)
        {
            if (DateOnly.TryParse(cle, out var jour) && jour < limite)
            {
                aRetirer.Add(cle);
            }
        }

        foreach (var cle in aRetirer)
        {
            _secondes.Remove(cle);
        }

        if (_debut is { } debut && debut < limite)
        {
            _debut = limite;
        }
    }

    private void Charger()
    {
        var texte = EcritureSure.LireTexte(_chemin, TailleMaxOctets, out var tropGrand);
        if (tropGrand || texte is null)
        {
            if (tropGrand)
            {
                EcritureSure.MettreDeCote(_chemin, _journal);
            }

            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(texte);
            var racine = doc.RootElement;
            if (racine.TryGetProperty("debut", out var debutEl)
                && debutEl.ValueKind == JsonValueKind.String
                && DateOnly.TryParse(debutEl.GetString(), out var debut))
            {
                _debut = debut;
            }

            if (racine.TryGetProperty("jours", out var jours) && jours.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in jours.EnumerateObject())
                {
                    if (prop.Value.TryGetInt32(out var secondes) && secondes > 0)
                    {
                        _secondes[prop.Name] = Math.Min(secondes, 86_400);
                    }
                }
            }
        }
        catch (JsonException)
        {
            EcritureSure.MettreDeCote(_chemin, _journal);
            _secondes.Clear();
            _debut = null;
        }
    }

    private void Enregistrer()
    {
        var jours = new Dictionary<string, int>(_secondes, StringComparer.Ordinal);
        var payload = new Dictionary<string, object?>
        {
            ["debut"] = _debut?.ToString("yyyy-MM-dd"),
            ["jours"] = jours,
        };
        var json = JsonSerializer.Serialize(payload);
        EcritureSure.EcrireTexteAtomique(_chemin, json, _journal);
    }
}
