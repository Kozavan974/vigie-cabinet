namespace Vigie.Core.Almapro;

/// <summary>
/// Motif typé d’un échec de lecture. Aucun chemin ni contenu n’y figure.
/// </summary>
public enum MotifLecture
{
    CheminInterdit,
    TropGros,
    Verrouille,
    DtdInterdite,
    BinaireInvalide,
    FormatNonVu,
    ErreurLecture,
}
