using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Vigie.Core.Canal;

namespace Vigie.Core.Protocole;

public enum IssueLectureTrame
{
    Ok,
    TropLong,
    MalForme,
}

/// <summary>
/// Trame : 4 octets gros-boutiste + JSON UTF-8 (1 Mo max). Version <c>v</c> lue sans
/// imposer N ; le refus N-2 se fait après parse.
/// </summary>
public static class LecteurTrame
{
    private static readonly UTF8Encoding Utf8Strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private static readonly JsonSerializerOptions OptionsEcriture = new()
    {
        PropertyNameCaseInsensitive = false,
        WriteIndented = false,
    };

    private static readonly Regex Identifiant = new(
        "^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static bool EssayerLireLongueur(ReadOnlySpan<byte> prefixe, out int longueur)
    {
        longueur = 0;
        if (prefixe.Length < 4)
        {
            return false;
        }

        longueur = BinaryPrimitives.ReadInt32BigEndian(prefixe);
        return longueur >= 0;
    }

    public static IssueLectureTrame LireJson(ReadOnlySpan<byte> octets, out EnveloppeCanal? enveloppe)
    {
        enveloppe = null;
        if (octets.Length > LimitesProtocole.TailleMaxJson)
        {
            return IssueLectureTrame.TropLong;
        }

        if (octets.Length == 0)
        {
            return IssueLectureTrame.MalForme;
        }

        string texte;
        try
        {
            texte = Utf8Strict.GetString(octets);
        }
        catch (DecoderFallbackException)
        {
            return IssueLectureTrame.MalForme;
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
            return IssueLectureTrame.MalForme;
        }

        using (document)
        {
            var racine = document.RootElement;
            if (racine.ValueKind != JsonValueKind.Object)
            {
                return IssueLectureTrame.MalForme;
            }

            if (!racine.TryGetProperty("v", out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out var version) || version < 1)
            {
                return IssueLectureTrame.MalForme;
            }

            if (!racine.TryGetProperty("type", out var typeEl) || typeEl.ValueKind != JsonValueKind.String)
            {
                return IssueLectureTrame.MalForme;
            }

            var type = typeEl.GetString();
            if (string.IsNullOrWhiteSpace(type))
            {
                return IssueLectureTrame.MalForme;
            }

            if (!racine.TryGetProperty("id", out var idEl) || idEl.ValueKind != JsonValueKind.String)
            {
                return IssueLectureTrame.MalForme;
            }

            var id = idEl.GetString();
            if (id is null || !Identifiant.IsMatch(id))
            {
                return IssueLectureTrame.MalForme;
            }

            if (!racine.TryGetProperty("reponseA", out var reponseAEl))
            {
                return IssueLectureTrame.MalForme;
            }

            string? reponseA = null;
            if (reponseAEl.ValueKind == JsonValueKind.String)
            {
                reponseA = reponseAEl.GetString();
                if (reponseA is null || !Identifiant.IsMatch(reponseA))
                {
                    return IssueLectureTrame.MalForme;
                }
            }
            else if (reponseAEl.ValueKind != JsonValueKind.Null)
            {
                return IssueLectureTrame.MalForme;
            }

            if (!racine.TryGetProperty("donnees", out var donnees) || donnees.ValueKind != JsonValueKind.Object)
            {
                return IssueLectureTrame.MalForme;
            }

            enveloppe = new EnveloppeCanal
            {
                V = version,
                Type = type,
                Id = id,
                ReponseA = reponseA,
                Donnees = donnees.Clone(),
            };
            return IssueLectureTrame.Ok;
        }
    }

    public static byte[] Ecrire(EnveloppeCanal enveloppe)
    {
        ArgumentNullException.ThrowIfNull(enveloppe);
        var json = JsonSerializer.SerializeToUtf8Bytes(enveloppe, OptionsEcriture);
        if (json.Length > LimitesProtocole.TailleMaxJson)
        {
            throw new InvalidOperationException("Message protocole trop long.");
        }

        var trame = new byte[4 + json.Length];
        BinaryPrimitives.WriteInt32BigEndian(trame.AsSpan(0, 4), json.Length);
        json.CopyTo(trame.AsSpan(4));
        return trame;
    }
}
