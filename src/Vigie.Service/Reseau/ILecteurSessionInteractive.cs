namespace Vigie.Service.Reseau;

/// <summary>
/// Lecture de la session Windows interactive (pour la présence).
/// </summary>
public interface ILecteurSessionInteractive
{
    /// <summary>
    /// Indique si une session interactive est ouverte et, le cas échéant, le nom
    /// d’utilisateur (jamais journalisé).
    /// </summary>
    (bool Ouverte, string? Nom) Lire();
}
