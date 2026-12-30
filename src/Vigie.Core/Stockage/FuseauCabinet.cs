namespace Vigie.Core.Stockage;

/// <summary>
/// Conversion vers le fuseau du cabinet. Repli : fuseau local de l'horloge.
/// Seules <see cref="TimeZoneNotFoundException"/> et
/// <see cref="InvalidTimeZoneException"/> déclenchent le repli.
/// </summary>
internal static class FuseauCabinet
{
    public static TimeZoneInfo Resoudre(string? idCabinet, TimeProvider horloge)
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

    public static DateTimeOffset Convertir(DateTimeOffset valeur, string? idCabinet, TimeProvider horloge) =>
        TimeZoneInfo.ConvertTime(valeur, Resoudre(idCabinet, horloge));
}
