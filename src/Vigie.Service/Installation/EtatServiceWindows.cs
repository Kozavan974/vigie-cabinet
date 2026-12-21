namespace Vigie.Service.Installation;

public sealed class EtatServiceWindows
{
    public bool Existe { get; init; }

    public bool LocalSystem { get; init; }

    public bool DemarrageAutomatiqueNonDiffere { get; init; }

    public bool RecuperationConfiguree { get; init; }

    public bool EnMarche { get; init; }
}
