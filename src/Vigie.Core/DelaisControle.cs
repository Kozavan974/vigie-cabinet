namespace Vigie.Core;

public static class DelaisControle
{
    public static readonly TimeSpan Leger = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan Lourd = TimeSpan.FromSeconds(60);

    public static TimeSpan Pour(Cout cout) => cout switch
    {
        Cout.Leger => Leger,
        Cout.Lourd => Lourd,
        _ => throw new ArgumentOutOfRangeException(nameof(cout), cout, null),
    };
}
