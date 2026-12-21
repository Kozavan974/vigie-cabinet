namespace Vigie.Service.Tests.Canal;

internal sealed class HorlogeEssai : TimeProvider
{
    private DateTimeOffset _utc;

    public HorlogeEssai()
        : this(new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.FromHours(4)))
    {
    }

    public HorlogeEssai(DateTimeOffset utc)
    {
        _utc = utc.ToUniversalTime();
    }

    public override DateTimeOffset GetUtcNow() => _utc;

    public void Avancer(TimeSpan duree) => _utc += duree;
}
