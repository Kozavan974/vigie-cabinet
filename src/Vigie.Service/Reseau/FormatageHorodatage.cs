using System.Globalization;

namespace Vigie.Service.Reseau;

/// <summary>
/// Horodatage du protocole : ISO 8601 avec décalage, précision à la seconde.
/// Le fuseau vient de <c>cabinet.fuseau</c> s'il est connu, sinon de l'horloge.
/// </summary>
internal static class FormatageHorodatage
{
    public static TimeZoneInfo ResoudreFuseau(string? idCabinet, TimeProvider horloge)
    {
        ArgumentNullException.ThrowIfNull(horloge);

        if (!string.IsNullOrWhiteSpace(idCabinet))
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(idCabinet);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return horloge.LocalTimeZone;
    }

    public static string Formater(DateTimeOffset valeur, TimeZoneInfo fuseau)
    {
        ArgumentNullException.ThrowIfNull(fuseau);

        var local = TimeZoneInfo.ConvertTime(valeur, fuseau);
        var tronque = new DateTimeOffset(
            local.Year,
            local.Month,
            local.Day,
            local.Hour,
            local.Minute,
            local.Second,
            local.Offset);
        return tronque.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
    }

    public static string? Formater(DateTimeOffset? valeur, TimeZoneInfo fuseau) =>
        valeur is null ? null : Formater(valeur.Value, fuseau);
}
