using Vigie.Core.Canal;

namespace Vigie.Service.Canal;

public sealed class OptionsCanal
{
    public string NomCanal { get; init; } = LimitesCanal.NomProduction;

    public string DossierInstallation { get; init; } =
        Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;

    public IVerificateurIdentite? Identite { get; init; }

    public ISondeElevation? Elevation { get; init; }
}
