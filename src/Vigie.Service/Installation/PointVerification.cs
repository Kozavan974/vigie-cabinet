using Vigie.Core;

namespace Vigie.Service.Installation;

public sealed class PointVerification
{
    public required string Cle { get; init; }

    public required Niveau Niveau { get; init; }
}
