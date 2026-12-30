using System.Collections;
using System.Globalization;
using System.Text.Json;

namespace Vigie.Core;

/// <summary>
/// Liste blanche des détails techniques d'un résultat : scalaires ou collections
/// simples, bornés. Jamais de pile, d'exception brute ni de texte d'affichage.
/// </summary>
public static class FiltreDetails
{
    public const int ClesMax = 32;
    public const int ElementsMax = 32;
    public const int LongueurTexteMax = 256;
    public const int ProfondeurMax = 2;

    private static readonly HashSet<string> ClesInterdites = new(StringComparer.OrdinalIgnoreCase)
    {
        "stack", "stacktrace", "stackTrace", "exception", "innerexception",
        "message", "texte", "affichage", "constat", "pourquoi",
    };

    public static IReadOnlyDictionary<string, object?> Filtrer(IReadOnlyDictionary<string, object?>? details)
    {
        if (details is null || details.Count == 0)
        {
            return ResultatControle.DetailsVides;
        }

        var propres = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var paire in details)
        {
            if (propres.Count >= ClesMax)
            {
                break;
            }

            if (!CleAutorisee(paire.Key) || !EssayerValeur(paire.Value, 0, out var valeur))
            {
                continue;
            }

            propres[paire.Key] = valeur;
        }

        return propres;
    }

    public static IReadOnlyDictionary<string, object?> DepuisChaines(IReadOnlyDictionary<string, string>? details)
    {
        if (details is null || details.Count == 0)
        {
            return ResultatControle.DetailsVides;
        }

        var brut = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var paire in details)
        {
            brut[paire.Key] = paire.Value;
        }

        return Filtrer(brut);
    }

    private static bool CleAutorisee(string? cle)
    {
        if (string.IsNullOrWhiteSpace(cle) || cle.Length > 64)
        {
            return false;
        }

        if (ClesInterdites.Contains(cle))
        {
            return false;
        }

        foreach (var c in cle)
        {
            if (!char.IsAsciiLetterOrDigit(c) && c is not '_' and not '-')
            {
                return false;
            }
        }

        return true;
    }

    private static bool EssayerValeur(object? valeur, int profondeur, out object? propre)
    {
        propre = null;
        if (valeur is null)
        {
            return true;
        }

        if (valeur is JsonElement element)
        {
            return EssayerJson(element, profondeur, out propre);
        }

        switch (valeur)
        {
            case bool or byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal:
                propre = valeur;
                return true;
            case string texte:
                if (!TexteAutorise(texte))
                {
                    return false;
                }

                propre = texte;
                return true;
            case DateTimeOffset dto:
                propre = dto;
                return true;
            case DateTime dt:
                propre = dt;
                return true;
        }

        if (profondeur >= ProfondeurMax)
        {
            return false;
        }

        if (valeur is IEnumerable enumerable and not string)
        {
            var liste = new List<object?>();
            foreach (var item in enumerable)
            {
                if (liste.Count >= ElementsMax)
                {
                    break;
                }

                if (!EssayerValeur(item, profondeur + 1, out var enfant))
                {
                    return false;
                }

                liste.Add(enfant);
            }

            propre = liste;
            return true;
        }

        return false;
    }

    private static bool EssayerJson(JsonElement element, int profondeur, out object? propre)
    {
        propre = null;
        switch (element.ValueKind)
        {
            case JsonValueKind.Null:
                return true;
            case JsonValueKind.True:
            case JsonValueKind.False:
                propre = element.GetBoolean();
                return true;
            case JsonValueKind.Number:
                if (element.TryGetInt64(out var entier))
                {
                    propre = entier;
                    return true;
                }

                if (element.TryGetDouble(out var reel))
                {
                    propre = reel;
                    return true;
                }

                return false;
            case JsonValueKind.String:
                var texte = element.GetString() ?? "";
                if (!TexteAutorise(texte))
                {
                    return false;
                }

                propre = texte;
                return true;
            case JsonValueKind.Array:
                if (profondeur >= ProfondeurMax)
                {
                    return false;
                }

                var liste = new List<object?>();
                foreach (var item in element.EnumerateArray())
                {
                    if (liste.Count >= ElementsMax)
                    {
                        break;
                    }

                    if (!EssayerJson(item, profondeur + 1, out var enfant))
                    {
                        return false;
                    }

                    liste.Add(enfant);
                }

                propre = liste;
                return true;
            default:
                return false;
        }
    }

    private static bool TexteAutorise(string texte)
    {
        if (texte.Length > LongueurTexteMax)
        {
            return false;
        }

        if (texte.Contains("   at ", StringComparison.Ordinal) ||
            texte.Contains("StackTrace", StringComparison.OrdinalIgnoreCase) ||
            texte.Contains('\n') ||
            texte.Contains('\r'))
        {
            return false;
        }

        return true;
    }

    public static string FormaterScalaire(object? valeur) => valeur switch
    {
        null => "",
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture) ?? "",
        _ => valeur.ToString() ?? "",
    };
}
