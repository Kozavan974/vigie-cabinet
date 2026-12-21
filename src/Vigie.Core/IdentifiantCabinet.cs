using System.Globalization;
using System.Text;

namespace Vigie.Core;

/// <summary>
/// Identifiant public : 5 premières lettres utiles (majuscules, sans accents ni espaces)
/// puis les 4 premiers caractères hexadécimaux de l’empreinte SHA-256 du certificat d’autorité.
/// Les préfixes génériques (cabinet, des, dr…) sont ignorés en tête de nom.
/// </summary>
public static class IdentifiantCabinet
{
    private static readonly string[] PrefixesMultiMots =
    [
        "MAISON DE SANTE",
        "CENTRE MEDICAL",
    ];

    private static readonly HashSet<string> PrefixesUnMot = new(StringComparer.Ordinal)
    {
        "CABINET",
        "MSP",
        "SCM",
        "SELARL",
        "DOCTEUR",
        "DR",
        "DE",
        "DU",
        "DES",
        "LE",
        "LA",
        "LES",
        "D",
        "L",
    };

    public static string Calculer(string nomCabinet, string empreinteSha256Hex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nomCabinet);
        ArgumentException.ThrowIfNullOrWhiteSpace(empreinteSha256Hex);

        var lettres = ExtraireLettresUtiles(nomCabinet);
        if (lettres.Length == 0)
        {
            throw new ArgumentException("Le nom du cabinet ne contient aucune lettre.", nameof(nomCabinet));
        }

        var prefixe = lettres.Length <= 5 ? lettres : lettres[..5];
        var hex = empreinteSha256Hex.Trim();
        if (hex.Length < 4)
        {
            throw new ArgumentException("Empreinte trop courte.", nameof(empreinteSha256Hex));
        }

        return prefixe + "-" + hex[..4].ToUpperInvariant();
    }

    private static string ExtraireLettresUtiles(string nom)
    {
        var mots = ExtraireMots(nom);
        var restants = RetirerPrefixes(mots);
        var lettres = string.Concat(restants);
        if (lettres.Length > 0)
        {
            return lettres;
        }

        return string.Concat(mots);
    }

    private static List<string> ExtraireMots(string nom)
    {
        var formeD = nom.Normalize(NormalizationForm.FormD);
        var mots = new List<string>();
        var courant = new StringBuilder();
        foreach (var c in formeD)
        {
            var categorie = CharUnicodeInfo.GetUnicodeCategory(c);
            if (categorie == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetter(c))
            {
                courant.Append(char.ToUpperInvariant(c));
                continue;
            }

            if (courant.Length > 0)
            {
                mots.Add(courant.ToString());
                courant.Clear();
            }
        }

        if (courant.Length > 0)
        {
            mots.Add(courant.ToString());
        }

        return mots;
    }

    private static List<string> RetirerPrefixes(List<string> mots)
    {
        var i = 0;
        while (i < mots.Count)
        {
            var avance = AvancePrefixe(mots, i);
            if (avance == 0)
            {
                break;
            }

            i += avance;
        }

        return mots.GetRange(i, mots.Count - i);
    }

    private static int AvancePrefixe(List<string> mots, int debut)
    {
        foreach (var prefixe in PrefixesMultiMots)
        {
            var parts = prefixe.Split(' ');
            if (debut + parts.Length > mots.Count)
            {
                continue;
            }

            var ok = true;
            for (var k = 0; k < parts.Length; k++)
            {
                if (!string.Equals(mots[debut + k], parts[k], StringComparison.Ordinal))
                {
                    ok = false;
                    break;
                }
            }

            if (ok)
            {
                return parts.Length;
            }
        }

        return PrefixesUnMot.Contains(mots[debut]) ? 1 : 0;
    }
}
