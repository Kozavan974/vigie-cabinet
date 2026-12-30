namespace Vigie.Core;

public static class NiveauCompte
{
    /// <summary>
    /// Seul <see cref="Niveau.EnOrdre"/> compte comme réussi.
    /// <see cref="Niveau.NonVerifie"/> et <see cref="Niveau.AVerifierSurLePoste"/> ne le sont jamais.
    /// </summary>
    public static bool CompteCommeReussi(this Niveau niveau) => niveau == Niveau.EnOrdre;
}
