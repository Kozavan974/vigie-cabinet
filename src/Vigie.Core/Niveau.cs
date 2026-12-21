namespace Vigie.Core;

/// <summary>
/// Niveaux d'un résultat de contrôle. Les noms du schéma JSON sont dans
/// <see cref="NomsSchema"/>.
/// </summary>
public enum Niveau
{
    EnOrdre,
    Information,
    ASurveiller,
    Probleme,
    NonVerifie,
    SansObjet,
    AVerifierSurLePoste,
}
