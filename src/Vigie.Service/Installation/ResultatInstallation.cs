namespace Vigie.Service.Installation;

public sealed class ResultatInstallation
{
    public bool Ok { get; init; }

    public string? Motif { get; init; }

    public string? CodeCabinet { get; init; }

    public ResultatVerificationInstallation? Verification { get; init; }

    public IReadOnlyList<string> Etapes { get; init; } = [];
}
