namespace Vigie.Core.Almapro;

/// <summary>
/// Faits issus de MedicalProject.ini (liste blanche). Aucune autre clé ne sort du lecteur.
/// </summary>
public sealed class LectureMedicalProject
{
    public bool FichierPresent { get; init; }

    public bool FichierIllisible { get; init; }

    /// <summary>Vrai si le nom de repli <c>medicalprojet.ini</c> a été lu.</summary>
    public bool NomDeRepli { get; init; }

    public string? Version { get; init; }

    public string? ServerName { get; init; }

    public bool CleServerNameEnDouble { get; init; }

    public bool? RepAlmaproPartage { get; init; }

    public string? CheminSauvegarde { get; init; }

    /// <summary>Base AlmaPro sur ce poste selon les règles de fichiers-almapro.md §4.</summary>
    public bool BaseIci { get; init; }

    public bool AdresseTailscale { get; init; }

    public bool AdressePublique { get; init; }

    public bool AdressePrivee { get; init; }

    public bool NomAResoudre { get; init; }

    public static LectureMedicalProject Absent() => new()
    {
        FichierPresent = false,
        BaseIci = false,
    };

    public static LectureMedicalProject Illisible() => new()
    {
        FichierPresent = true,
        FichierIllisible = true,
        BaseIci = false,
    };
}
