using Vigie.Core.Almapro;

namespace Vigie.Core.Faits;

public sealed class SourceSauvegardeFaits
{
    public required string Chemin { get; init; }

    public required string Origine { get; init; }

    public AccesDossier Acces { get; init; }

    public bool EstUnc { get; init; }

    public IReadOnlyList<MetadonneeFichierFaits> Fichiers { get; init; } = [];
}

public sealed class FaitsSauvegarde
{
    public DateTimeOffset Maintenant { get; init; }

    public string FuseauId { get; init; } = TimeZoneInfo.Local.Id;

    public int SeuilSurveillerJours { get; init; } = 1;

    public int SeuilProblemeJours { get; init; } = 3;

    public DateTimeOffset? DateDerniereSauvegarde { get; init; }

    public long? TailleDerniereSauvegarde { get; init; }

    public string? CheminDerniereSauvegarde { get; init; }

    public string? VersionAlmaproSauvegarde { get; init; }

    public string? VersionAlmaproServeur { get; init; }

    public bool VersionTxtPresent { get; init; }

    public bool VersionTxtDateInvalide { get; init; }

    public IReadOnlyList<SourceSauvegardeFaits> SourcesAnnoncees { get; init; } = [];

    public IReadOnlyList<string> DossiersDetectes { get; init; } = [];

    public bool AucunFichierSauvegarde { get; init; }

    public DateOnly? DebutHistoriqueActivite { get; init; }

    public int JoursOuvertureObserves { get; init; }

    public int JoursOuvertureDepuisSauvegarde { get; init; }

    public int JoursCalendairesDepuisSauvegarde { get; init; }

    public long? EspaceLibreOctets { get; init; }

    public IReadOnlyList<int>? DisquesSauvegarde { get; init; }

    public IReadOnlyList<int>? DisquesDonnees { get; init; }

    public string? Datadir { get; init; }

    public string? NoteMyIni { get; init; }

    public string? ServiceCloud { get; init; }

    public bool ModulePresent { get; init; }

    public bool ModuleProcessus { get; init; }

    public bool ModuleInscritDemarrage { get; init; }

    public bool SessionInteractiveOuverte { get; init; }

    public bool HorsPoste { get; init; }
}

public static class CheminsFaits
{
    public const string DossierModule =
        @"C:\Program Files (x86)\Sauvegarde autonome AlmaPro MySQL";

    public const string NomExeModule = "Sauvegarde autonome AlmaPro MySQL.exe";

    public const string DossierSauvegardeDefaut = @"C:\svgalmapromysql-physique";

    public static string ExeModule => Path.Combine(DossierModule, NomExeModule);

    public static string VersionTxt => Path.Combine(DossierModule, "version.txt");

    public static string SauvegardeTxt => Path.Combine(DossierModule, "sauvegarde.txt");

    public static bool EstUnc(string? chemin) =>
        !string.IsNullOrWhiteSpace(chemin)
        && (chemin.StartsWith(@"\\", StringComparison.Ordinal)
            || chemin.StartsWith("//", StringComparison.Ordinal));

    public static string AbregerUsers(string chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin))
        {
            return chemin;
        }

        var normalise = chemin.Replace('/', '\\');
        const string prefixe = @"C:\Users\";
        if (!normalise.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase))
        {
            return chemin;
        }

        var reste = normalise[prefixe.Length..];
        var sep = reste.IndexOf('\\');
        if (sep < 0)
        {
            return @"C:\Users\…\";
        }

        return @"C:\Users\…\" + reste[(sep + 1)..];
    }
}
