using System.Text;
using System.Text.Json;

namespace Vigie.Core.Protocole;

/// <summary>
/// Paquets UDP 47852 : demande et réponse minimales.
/// </summary>
public static class DecouverteUdp
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    public static byte[] CreerDemande()
    {
        var json = """{"vigie":"decouverte","v":1}""";
        return Utf8.GetBytes(json);
    }

    public static byte[] CreerReponse(string nomWindows, string versionVigie)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nomWindows);
        ArgumentException.ThrowIfNullOrWhiteSpace(versionVigie);
        var payload = JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object>
        {
            ["vigie"] = "serveur",
            ["v"] = 1,
            ["nomWindows"] = nomWindows,
            ["versionVigie"] = versionVigie,
        });
        if (payload.Length > LimitesProtocole.TailleMaxDecouverteUdp)
        {
            throw new InvalidOperationException("Réponse de découverte trop longue.");
        }

        return payload;
    }

    public static bool EstDemandeValide(ReadOnlySpan<byte> octets)
    {
        if (octets.Length == 0 || octets.Length > LimitesProtocole.TailleMaxDecouverteUdp)
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(octets.ToArray(), new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Disallow,
                AllowTrailingCommas = false,
                MaxDepth = 4,
            });
            var racine = document.RootElement;
            if (racine.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            return racine.TryGetProperty("vigie", out var vigie)
                && vigie.ValueKind == JsonValueKind.String
                && vigie.GetString() == "decouverte"
                && racine.TryGetProperty("v", out var v)
                && v.ValueKind == JsonValueKind.Number
                && v.TryGetInt32(out var version)
                && version == 1;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static bool EssayerLireReponse(ReadOnlySpan<byte> octets, out string? nomWindows, out string? versionVigie)
    {
        nomWindows = null;
        versionVigie = null;
        if (octets.Length == 0 || octets.Length > LimitesProtocole.TailleMaxDecouverteUdp)
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(octets.ToArray(), new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Disallow,
                AllowTrailingCommas = false,
                MaxDepth = 4,
            });
            var racine = document.RootElement;
            if (racine.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (!racine.TryGetProperty("vigie", out var vigie)
                || vigie.GetString() != "serveur"
                || !racine.TryGetProperty("v", out var v)
                || !v.TryGetInt32(out var version)
                || version != 1)
            {
                return false;
            }

            if (!racine.TryGetProperty("nomWindows", out var nom) || nom.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            if (!racine.TryGetProperty("versionVigie", out var ver) || ver.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            nomWindows = nom.GetString();
            versionVigie = ver.GetString();
            return !string.IsNullOrWhiteSpace(nomWindows) && !string.IsNullOrWhiteSpace(versionVigie);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
