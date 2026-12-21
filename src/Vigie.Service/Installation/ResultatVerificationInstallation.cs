using Vigie.Core;

namespace Vigie.Service.Installation;

public sealed class ResultatVerificationInstallation
{
    public bool Ok { get; init; }

    public DateTimeOffset Horodatage { get; init; }

    public IReadOnlyList<PointVerification> Points { get; init; } = [];

    public static ResultatVerificationInstallation Depuis(IReadOnlyList<PointVerification> points, DateTimeOffset horodatage)
    {
        var ok = points.All(p => p.Niveau is Niveau.EnOrdre or Niveau.Information or Niveau.SansObjet);
        return new ResultatVerificationInstallation
        {
            Ok = ok,
            Horodatage = horodatage,
            Points = points,
        };
    }
}
