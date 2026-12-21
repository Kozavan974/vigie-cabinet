using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vigie.Core.Canal;

/// <summary>
/// Enveloppe JSON commune au protocole entre postes et au canal local.
/// </summary>
public sealed class EnveloppeCanal
{
    [JsonPropertyName("v")]
    public int V { get; set; } = LimitesCanal.VersionProtocole;

    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("reponseA")]
    public string? ReponseA { get; set; }

    [JsonPropertyName("donnees")]
    public JsonElement Donnees { get; set; }

    public static EnveloppeCanal Demande(string type, JsonElement donnees) => new()
    {
        V = LimitesCanal.VersionProtocole,
        Type = type,
        Id = Guid.NewGuid().ToString("D"),
        ReponseA = null,
        Donnees = donnees,
    };

    public static EnveloppeCanal Reponse(string type, string reponseA, JsonElement donnees) => new()
    {
        V = LimitesCanal.VersionProtocole,
        Type = type,
        Id = Guid.NewGuid().ToString("D"),
        ReponseA = reponseA,
        Donnees = donnees,
    };
}
