using System.Text.Json;

namespace Vigie.Core.Faits;

/// <summary>
/// Valeurs de référence du fichier des pannes connues. Fichier à côté de
/// l’exécutable s’il est valide, sinon ressource embarquée.
/// </summary>
public sealed class ReferencesPannesConnues
{
    public const string NomFichier = "pannes-connues.json";
    public const string NomRessource = "Vigie.Core.pannes-connues.json";
    public const int TailleMaxOctets = 2_097_152;

    private static readonly JsonSerializerOptions OptionsJson = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public string? AlmaproMinForApCV { get; init; }

    public IReadOnlyDictionary<string, IReadOnlyList<string>> TimeServersByRegion { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);

    public static ReferencesPannesConnues Charger(string? dossierProgramme = null)
    {
        var dossier = dossierProgramme ?? AppContext.BaseDirectory;
        var externe = Path.Combine(dossier, NomFichier);
        if (EssayerFichier(externe, out var depuisFichier))
        {
            return depuisFichier;
        }

        if (EssayerRessource(out var depuisRessource))
        {
            return depuisRessource;
        }

        return new ReferencesPannesConnues();
    }

    public IReadOnlyList<string> ServeursPour(string? region)
    {
        if (string.IsNullOrWhiteSpace(region))
        {
            return [];
        }

        return TimeServersByRegion.TryGetValue(region, out var liste) ? liste : [];
    }

    internal static bool EssayerFichier(string chemin, out ReferencesPannesConnues references)
    {
        references = new ReferencesPannesConnues();
        try
        {
            if (!File.Exists(chemin))
            {
                return false;
            }

            var info = new FileInfo(chemin);
            if (info.Length <= 0 || info.Length > TailleMaxOctets)
            {
                return false;
            }

            using var flux = new FileStream(
                chemin,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            return EssayerLire(flux, out references);
        }
        catch (Exception)
        {
            return false;
        }
    }

    internal static bool EssayerRessource(out ReferencesPannesConnues references)
    {
        references = new ReferencesPannesConnues();
        try
        {
            using var flux = typeof(ReferencesPannesConnues).Assembly.GetManifestResourceStream(NomRessource);
            return flux is not null && EssayerLire(flux, out references);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool EssayerLire(Stream flux, out ReferencesPannesConnues references)
    {
        references = new ReferencesPannesConnues();
        try
        {
            var doc = JsonSerializer.Deserialize<FichierPannes>(flux, OptionsJson);
            if (doc?.References is null)
            {
                return false;
            }

            var serveurs = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
            if (doc.References.TimeServersByRegion is not null)
            {
                foreach (var paire in doc.References.TimeServersByRegion)
                {
                    if (string.IsNullOrWhiteSpace(paire.Key) || paire.Value is null)
                    {
                        continue;
                    }

                    serveurs[paire.Key] = paire.Value
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .Select(s => s.Trim())
                        .ToArray();
                }
            }

            references = new ReferencesPannesConnues
            {
                AlmaproMinForApCV = string.IsNullOrWhiteSpace(doc.References.AlmaproMinForApCV)
                    ? null
                    : doc.References.AlmaproMinForApCV.Trim(),
                TimeServersByRegion = serveurs,
            };
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private sealed class FichierPannes
    {
        public ReferencesPannes? References { get; set; }
    }

    private sealed class ReferencesPannes
    {
        public string? AlmaproMinForApCV { get; set; }

        public Dictionary<string, string[]>? TimeServersByRegion { get; set; }
    }
}
