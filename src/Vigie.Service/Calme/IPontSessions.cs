namespace Vigie.Service.Calme;

/// <summary>
/// Interroge les icônes des sessions ouvertes via <c>session.inactivite.lire</c>.
/// </summary>
public interface IPontSessions
{
    MesureInactivite Lire();
}
