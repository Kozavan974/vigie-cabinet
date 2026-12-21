using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vigie.Core.Stockage;

internal sealed class ConvertisseurNiveau : JsonConverter<Niveau>
{
    public override Niveau Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var nom = reader.GetString();
        if (!NomsSchema.TryNiveau(nom, out var niveau))
        {
            throw new JsonException("Niveau hors schéma.");
        }

        return niveau;
    }

    public override void Write(Utf8JsonWriter writer, Niveau value, JsonSerializerOptions options) =>
        writer.WriteStringValue(NomsSchema.De(value));
}

internal sealed class ConvertisseurContexte : JsonConverter<Contexte>
{
    public override Contexte Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var nom = reader.GetString();
        if (!NomsSchema.TryContexte(nom, out var contexte))
        {
            throw new JsonException("Contexte hors schéma.");
        }

        return contexte;
    }

    public override void Write(Utf8JsonWriter writer, Contexte value, JsonSerializerOptions options) =>
        writer.WriteStringValue(NomsSchema.De(value));
}

internal sealed class ConvertisseurHorodatage : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var texte = reader.GetString();
        if (texte is null ||
            !DateTimeOffset.TryParse(texte, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var valeur))
        {
            throw new JsonException("Horodatage invalide.");
        }

        return valeur;
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(Formater(value));

    internal static string Formater(DateTimeOffset value)
    {
        var tronque = new DateTimeOffset(
            value.Year,
            value.Month,
            value.Day,
            value.Hour,
            value.Minute,
            value.Second,
            value.Offset);
        return tronque.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
    }
}

internal sealed class ConvertisseurHorodatageNullable : JsonConverter<DateTimeOffset?>
{
    public override DateTimeOffset? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        var texte = reader.GetString();
        if (texte is null ||
            !DateTimeOffset.TryParse(texte, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var valeur))
        {
            throw new JsonException("Horodatage invalide.");
        }

        return valeur;
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteStringValue(ConvertisseurHorodatage.Formater(value.Value));
    }
}
