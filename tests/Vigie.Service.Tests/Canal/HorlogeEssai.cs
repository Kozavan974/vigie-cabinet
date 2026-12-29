namespace Vigie.Service.Tests.Canal;

internal sealed class HorlogeEssai : TimeProvider
{
    private DateTimeOffset _utc;
    private readonly TimeZoneInfo? _fuseauLocal;

    public HorlogeEssai()
        : this(new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.FromHours(4)))
    {
    }

    public HorlogeEssai(DateTimeOffset utc)
        : this(utc, fuseauLocal: null)
    {
    }

    public HorlogeEssai(DateTimeOffset utc, TimeZoneInfo? fuseauLocal)
    {
        _utc = utc.ToUniversalTime();
        _fuseauLocal = fuseauLocal;
    }

    public override DateTimeOffset GetUtcNow() => _utc;

    public override TimeZoneInfo LocalTimeZone => _fuseauLocal ?? base.LocalTimeZone;

    public void Avancer(TimeSpan duree) => _utc += duree;
}
