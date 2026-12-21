using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vigie.Core.Stockage;

internal static class OptionsJson
{
    public static JsonSerializerOptions Compactes { get; } = Creer(indente: false);

    public static JsonSerializerOptions Indentees { get; } = Creer(indente: true);

    private static JsonSerializerOptions Creer(bool indente)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = false,
            WriteIndented = indente,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
            ReadCommentHandling = JsonCommentHandling.Disallow,
            AllowTrailingCommas = false,
        };
        options.Converters.Add(new ConvertisseurNiveau());
        options.Converters.Add(new ConvertisseurContexte());
        options.Converters.Add(new ConvertisseurHorodatage());
        options.Converters.Add(new ConvertisseurHorodatageNullable());
        return options;
    }
}
