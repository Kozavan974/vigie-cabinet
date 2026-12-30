namespace Vigie.Core.Almapro;

/// <summary>
/// Analyse INI en liste blanche. Les clés hors liste ne sont jamais mémorisées.
/// </summary>
internal static class LecteurIni
{
    public static ResultatIni Analyser(
        string texte,
        Func<string, string, bool> cleAutorisee,
        bool commentairesDiese = false,
        bool normaliserTiret = false,
        bool retirerGuillemets = false)
    {
        ArgumentNullException.ThrowIfNull(texte);
        ArgumentNullException.ThrowIfNull(cleAutorisee);

        var valeurs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var vues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var doubles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cleEnDouble = false;
        var section = "";

        using var lecteur = new StringReader(texte);
        while (lecteur.ReadLine() is { } ligneBrute)
        {
            var ligne = ligneBrute.Trim();
            if (ligne.Length == 0 || ligne[0] == ';')
            {
                continue;
            }

            if (commentairesDiese && ligne[0] == '#')
            {
                continue;
            }

            if (ligne[0] == '[' && ligne[^1] == ']')
            {
                section = ligne[1..^1].Trim();
                continue;
            }

            var egal = ligne.IndexOf('=');
            if (egal <= 0)
            {
                continue;
            }

            var cle = ligne[..egal].Trim();
            var valeur = ligne[(egal + 1)..].Trim();
            if (normaliserTiret)
            {
                cle = cle.Replace('-', '_');
            }

            if (retirerGuillemets)
            {
                valeur = RetirerGuillemets(valeur);
            }

            if (!cleAutorisee(section, cle))
            {
                continue;
            }

            var identite = section + "/" + cle;
            if (!vues.Add(identite))
            {
                cleEnDouble = true;
                doubles.Add(identite);
                continue;
            }

            valeurs[identite] = valeur;
        }

        return new ResultatIni(valeurs, cleEnDouble, doubles);
    }

    public static string? Valeur(ResultatIni ini, string section, string cle)
    {
        return ini.Valeurs.TryGetValue(section + "/" + cle, out var valeur) ? valeur : null;
    }

    public static bool? Booleen(string? valeur)
    {
        if (valeur is null)
        {
            return null;
        }

        if (valeur.Equals("TRUE", StringComparison.OrdinalIgnoreCase) || valeur == "1")
        {
            return true;
        }

        if (valeur.Equals("FALSE", StringComparison.OrdinalIgnoreCase) || valeur == "0")
        {
            return false;
        }

        return null;
    }

    public static bool CleEgale(string a, string b) =>
        string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static string RetirerGuillemets(string valeur)
    {
        if (valeur.Length >= 2 && valeur[0] == '"' && valeur[^1] == '"')
        {
            return valeur[1..^1];
        }

        return valeur;
    }
}

internal sealed class ResultatIni
{
    public ResultatIni(Dictionary<string, string> valeurs, bool cleEnDouble, HashSet<string> doubles)
    {
        Valeurs = valeurs;
        CleEnDouble = cleEnDouble;
        Doubles = doubles;
    }

    public Dictionary<string, string> Valeurs { get; }

    public bool CleEnDouble { get; }

    public HashSet<string> Doubles { get; }
}
