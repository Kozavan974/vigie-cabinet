using System.Text.Json;

namespace Vigie.Core.Stockage;

internal static class FiltreSecrets
{
    private static readonly HashSet<string> ObjetsAutorises = new(StringComparer.OrdinalIgnoreCase)
    {
        "secrets",
        "motDePasseMessagerie",
        "codeProtection",
        "verificateurSrp",
        "cleHmacCopies",
        "codeCabinet",
    };

    public static bool ContientSecretEnClair(JsonElement element) =>
        ContientSecretEnClair(element, nomParent: null);

    public static bool LigneInterdite(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return true;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return ContientSecretEnClair(document.RootElement) || ContientPhraseRecherche(document.RootElement);
        }
        catch (JsonException)
        {
            return true;
        }
    }

    public static bool TexteSembleSecret(string texte)
    {
        if (string.IsNullOrEmpty(texte))
        {
            return false;
        }

        return ContientMot(texte, "motdepasse")
            || ContientMot(texte, "password")
            || ContientMot(texte, "phraseRecherche")
            || ContientMot(texte, "codeBcb")
            || ContientMot(texte, "noAdeli");
    }

    public static bool EstCleSensible(string nom)
    {
        if (ObjetsAutorises.Contains(nom))
        {
            return false;
        }

        var n = nom.Replace("_", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace("/", string.Empty, StringComparison.Ordinal);

        return ContientMot(n, "motdepasse")
            || ContientMot(n, "password")
            || ContientMot(n, "pwd")
            || ContientMot(n, "mdp")
            || ContientMot(n, "secret")
            || ContientMot(n, "token")
            || ContientMot(n, "codesecours")
            || ContientMot(n, "codebcb")
            || ContientMot(n, "noadeli")
            || ContientMot(n, "phraserecherche")
            || n.Equals("key", StringComparison.OrdinalIgnoreCase)
            || n.EndsWith("key", StringComparison.OrdinalIgnoreCase)
            || n.Contains("proxy", StringComparison.OrdinalIgnoreCase) && ContientMot(n, "login")
            || n.StartsWith("psc", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ContientSecretEnClair(JsonElement element, string? nomParent)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var propriete in element.EnumerateObject())
                {
                    if (EstCleSensible(propriete.Name) && ValeurEnClair(propriete.Value))
                    {
                        return true;
                    }

                    if (propriete.Name.Equals("codeProtection", StringComparison.OrdinalIgnoreCase) &&
                        propriete.Value.ValueKind == JsonValueKind.String &&
                        !string.IsNullOrEmpty(propriete.Value.GetString()))
                    {
                        return true;
                    }

                    if (propriete.Name.Equals("codeCabinet", StringComparison.OrdinalIgnoreCase) &&
                        propriete.Value.ValueKind == JsonValueKind.String &&
                        !string.IsNullOrEmpty(propriete.Value.GetString()))
                    {
                        return true;
                    }

                    if (ContientSecretEnClair(propriete.Value, propriete.Name))
                    {
                        return true;
                    }
                }

                return false;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    if (ContientSecretEnClair(item, nomParent))
                    {
                        return true;
                    }
                }

                return false;
            default:
                return false;
        }
    }

    private static bool ContientPhraseRecherche(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var propriete in element.EnumerateObject())
                {
                    if (propriete.Name.Equals("phraseRecherche", StringComparison.OrdinalIgnoreCase) ||
                        propriete.Name.Equals("phrase", StringComparison.OrdinalIgnoreCase) ||
                        propriete.Name.Equals("recherche", StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }

                    if (ContientPhraseRecherche(propriete.Value))
                    {
                        return true;
                    }
                }

                return false;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    if (ContientPhraseRecherche(item))
                    {
                        return true;
                    }
                }

                return false;
            default:
                return false;
        }
    }

    private static bool ValeurEnClair(JsonElement valeur) =>
        valeur.ValueKind is JsonValueKind.String or JsonValueKind.Number
        && !(valeur.ValueKind == JsonValueKind.String && string.IsNullOrEmpty(valeur.GetString()));

    private static bool ContientMot(string texte, string mot) =>
        texte.Contains(mot, StringComparison.OrdinalIgnoreCase);
}
