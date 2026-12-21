namespace Vigie.Core;

/// <summary>
/// Correspondance exacte avec la liste fermée de docs/architecture/stockage.md
/// et de protocole.md : enOrdre, information, aSurveiller, probleme, nonVerifie,
/// sansObjet, aVerifierSurLePoste. « Ne concerne pas ce poste » est le texte
/// d'affichage de sansObjet, pas une valeur du schéma.
/// </summary>
public static class NomsSchema
{
    public static string De(Niveau niveau) => niveau switch
    {
        Niveau.EnOrdre => "enOrdre",
        Niveau.Information => "information",
        Niveau.ASurveiller => "aSurveiller",
        Niveau.Probleme => "probleme",
        Niveau.NonVerifie => "nonVerifie",
        Niveau.SansObjet => "sansObjet",
        Niveau.AVerifierSurLePoste => "aVerifierSurLePoste",
        _ => throw new ArgumentOutOfRangeException(nameof(niveau), niveau, null),
    };

    public static string De(Contexte contexte) => contexte switch
    {
        Contexte.Service => "service",
        Contexte.Session => "session",
        _ => throw new ArgumentOutOfRangeException(nameof(contexte), contexte, null),
    };
}
