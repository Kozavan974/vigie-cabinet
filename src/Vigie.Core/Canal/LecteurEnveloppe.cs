using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Vigie.Core.Canal;

public enum IssueLectureCanal
{
    Ok,
    TropLong,
    MalForme,
}

/// <summary>
/// Lecture bornée d’une enveloppe. Champ inconnu ignoré. Champ obligatoire
/// manquant, JSON illisible ou identifiant hors format : mal formé.
/// </summary>
public static class LecteurEnveloppe
{
    private static readonly UTF8Encoding Utf8Strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = false,
        ReadCommentHandling = JsonCommentHandling.Disallow,
        AllowTrailingCommas = false,
    };

    private static readonly Regex Identifiant = new(
        "^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static IssueLectureCanal Lire(ReadOnlySpan<byte> octets, out EnveloppeCanal? enveloppe)
    {
        enveloppe = null;
        if (octets.Length > LimitesCanal.TailleMaxMessage)
        {
            return IssueLectureCanal.TropLong;
        }

        if (octets.Length == 0)
        {
            return IssueLectureCanal.MalForme;
        }

        string texte;
        try
        {
            texte = Utf8Strict.GetString(octets);
        }
        catch (DecoderFallbackException)
        {
            return IssueLectureCanal.MalForme;
        }

        return Lire(texte, out enveloppe);
    }

    public static IssueLectureCanal Lire(string texte, out EnveloppeCanal? enveloppe)
    {
        enveloppe = null;
        if (Utf8Strict.GetByteCount(texte) > LimitesCanal.TailleMaxMessage)
        {
            return IssueLectureCanal.TropLong;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(texte, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Disallow,
                AllowTrailingCommas = false,
                MaxDepth = 16,
            });
        }
        catch (JsonException)
        {
            return IssueLectureCanal.MalForme;
        }

        using (document)
        {
            var racine = document.RootElement;
            if (racine.ValueKind != JsonValueKind.Object)
            {
                return IssueLectureCanal.MalForme;
            }

            if (!racine.TryGetProperty("v", out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out var version) || version != LimitesCanal.VersionProtocole)
            {
                return IssueLectureCanal.MalForme;
            }

            if (!racine.TryGetProperty("type", out var typeEl) || typeEl.ValueKind != JsonValueKind.String)
            {
                return IssueLectureCanal.MalForme;
            }

            var type = typeEl.GetString();
            if (string.IsNullOrWhiteSpace(type))
            {
                return IssueLectureCanal.MalForme;
            }

            if (!racine.TryGetProperty("id", out var idEl) || idEl.ValueKind != JsonValueKind.String)
            {
                return IssueLectureCanal.MalForme;
            }

            var id = idEl.GetString();
            if (id is null || !Identifiant.IsMatch(id))
            {
                return IssueLectureCanal.MalForme;
            }

            if (!racine.TryGetProperty("reponseA", out var reponseAEl))
            {
                return IssueLectureCanal.MalForme;
            }

            string? reponseA = null;
            if (reponseAEl.ValueKind == JsonValueKind.String)
            {
                reponseA = reponseAEl.GetString();
                if (reponseA is null || !Identifiant.IsMatch(reponseA))
                {
                    return IssueLectureCanal.MalForme;
                }
            }
            else if (reponseAEl.ValueKind != JsonValueKind.Null)
            {
                return IssueLectureCanal.MalForme;
            }

            if (!racine.TryGetProperty("donnees", out var donnees) || donnees.ValueKind != JsonValueKind.Object)
            {
                return IssueLectureCanal.MalForme;
            }

            enveloppe = new EnveloppeCanal
            {
                V = version,
                Type = type,
                Id = id,
                ReponseA = reponseA,
                Donnees = donnees.Clone(),
            };
            return IssueLectureCanal.Ok;
        }
    }

    public static byte[] Ecrire(EnveloppeCanal enveloppe)
    {
        ArgumentNullException.ThrowIfNull(enveloppe);
        var octets = JsonSerializer.SerializeToUtf8Bytes(enveloppe, Options);
        if (octets.Length > LimitesCanal.TailleMaxMessage)
        {
            throw new InvalidOperationException("Message de canal trop long.");
        }

        return octets;
    }
}
