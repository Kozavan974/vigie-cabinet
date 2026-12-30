using System.Globalization;

namespace Vigie.Core.Almapro;

/// <summary>
/// Version AlmaPro : quatre nombres ou moins, partie absente = 0.
/// </summary>
public static class VersionAlmaPro
{
    public static bool TryParser(string? texte, out int[] parties)
    {
        parties = [0, 0, 0, 0];
        if (string.IsNullOrWhiteSpace(texte))
        {
            return false;
        }

        var morceaux = texte.Trim().Split('.');
        if (morceaux.Length is 0 or > 4)
        {
            return false;
        }

        for (var i = 0; i < morceaux.Length; i++)
        {
            if (!int.TryParse(morceaux[i], NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n < 0)
            {
                return false;
            }

            parties[i] = n;
        }

        return true;
    }

    public static int? Comparer(string? gauche, string? droite)
    {
        if (!TryParser(gauche, out var a) || !TryParser(droite, out var b))
        {
            return null;
        }

        for (var i = 0; i < 4; i++)
        {
            var c = a[i].CompareTo(b[i]);
            if (c != 0)
            {
                return c;
            }
        }

        return 0;
    }

    public static string? Afficher(string? texte)
    {
        if (!TryParser(texte, out var p))
        {
            return null;
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{p[0]}.{p[1]}.{p[2]} révision {p[3]}");
    }
}
