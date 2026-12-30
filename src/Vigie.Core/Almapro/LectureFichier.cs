namespace Vigie.Core.Almapro;

/// <summary>
/// Résultat d’une lecture : statut, motif éventuel, valeur en liste blanche.
/// </summary>
public sealed class LectureFichier<T>
{
    public StatutLecture Statut { get; init; }

    public MotifLecture? Motif { get; init; }

    public T? Valeur { get; init; }

    /// <summary>Vrai si une clé de la liste blanche était en double (première valeur gardée).</summary>
    public bool CleEnDouble { get; init; }

    public bool EstLu => Statut == StatutLecture.Lu && Valeur is not null;

    public static LectureFichier<T> Ok(T valeur, bool cleEnDouble = false) => new()
    {
        Statut = StatutLecture.Lu,
        Valeur = valeur,
        CleEnDouble = cleEnDouble,
    };

    public static LectureFichier<T> Absent() => new()
    {
        Statut = StatutLecture.Absent,
    };

    public static LectureFichier<T> Illisible(MotifLecture motif) => new()
    {
        Statut = StatutLecture.Illisible,
        Motif = motif,
    };

    public static LectureFichier<T> Refuse(MotifLecture motif) => new()
    {
        Statut = StatutLecture.Refuse,
        Motif = motif,
    };
}
