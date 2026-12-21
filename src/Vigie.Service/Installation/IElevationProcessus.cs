namespace Vigie.Service.Installation;

/// <summary>
/// Jeton élevé du processus courant (installation / désinstallation).
/// </summary>
public interface IElevationProcessus
{
    bool EstEleve();
}
