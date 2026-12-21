using System.Globalization;
using System.Text;

namespace Vigie.Core;

/// <summary>
/// Identifiant public : 5 premières lettres (majuscules, sans accents ni espaces)
/// puis les 4 premiers caractères hexadécimaux de l’empreinte SHA-256 du certificat d’autorité.
/// </summary>
public static class IdentifiantCabinet
{
    public static string Calculer(string nomCabinet, string empreinteSha256Hex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nomCabinet);
        ArgumentException.ThrowIfNullOrWhiteSpace(empreinteSha256Hex);

        var lettres = ExtraireLettres(nomCabinet);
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

    private static string ExtraireLettres(string nom)
    {
        var formeD = nom.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formeD.Length);
        foreach (var c in formeD)
        {
            var categorie = CharUnicodeInfo.GetUnicodeCategory(c);
            if (categorie == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetter(c))
            {
                sb.Append(char.ToUpperInvariant(c));
            }
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
