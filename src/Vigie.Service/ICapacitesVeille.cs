namespace Vigie.Service;

public interface ICapacitesVeille
{
    /// <summary>
    /// Vrai si le PC gère la veille moderne (AoAc). Faux si la lecture échoue.
    /// </summary>
    bool EstVeilleModerne();
}
