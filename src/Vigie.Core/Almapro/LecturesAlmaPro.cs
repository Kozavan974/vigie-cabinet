namespace Vigie.Core.Almapro;

public sealed class LectureAlmaver
{
    public string? Version { get; init; }
}

public sealed class LectureAnnuaire
{
    public string? DateMaj { get; init; }

    public string? PeriodeMajJour { get; init; }
}

public sealed class LectureDmpConnectParams
{
    public string? DmpFrameDumpPath { get; init; }

    public string? DossierResolu { get; init; }
}

public sealed class LectureParamPrescription
{
    public string? CheminMed { get; init; }
}

public sealed class LectureUninstall
{
    public IReadOnlyList<string> FichiersReference { get; init; } = [];

    public IReadOnlyList<string> CheminsMyIni { get; init; } = [];
}

public sealed class LectureConfigXml
{
    public string? NtpServer { get; init; }

    public string? NtpPort { get; init; }

    public string? ServiceLogLevel { get; init; }

    public string? DmpConnectLogLevel { get; init; }

    public string? TransactionDumpDirectory { get; init; }

    public string? ProxyServer { get; init; }

    public string? ProxyPort { get; init; }
}

public sealed class LectureMyIni
{
    public string? Port { get; init; }

    public string? DataDir { get; init; }

    public string? BindAddress { get; init; }
}

public sealed class LectureVersinfo
{
    public string? ProductName { get; init; }

    public string? ProductVersion { get; init; }

    public string? ProductConfiguration { get; init; }

    public string? ProductHash { get; init; }

    public string? ProductArchitecture { get; init; }
}

public sealed class LectureSedica
{
    public string? NbLecteur { get; init; }

    public string? Mode { get; init; }

    public IReadOnlyList<LecteurSedica> Lecteurs { get; init; } = [];
}

public sealed class LecteurSedica
{
    public required string Section { get; init; }

    public string? TypeLecteur { get; init; }

    public string? NumCoupleur { get; init; }

    public string? NomRessource { get; init; }
}

public sealed class LectureGalss
{
    public string? NbCanaux { get; init; }

    public IReadOnlyList<ProtocoleGalss> Protocoles { get; init; } = [];

    public IReadOnlyList<CanalGalss> Canaux { get; init; } = [];

    public IReadOnlyList<LadGalss> Lads { get; init; } = [];
}

public sealed class ProtocoleGalss
{
    public required string Section { get; init; }

    public string? NomLib { get; init; }
}

public sealed class CanalGalss
{
    public required string Section { get; init; }

    public string? TCanal { get; init; }

    public string? Index { get; init; }

    public string? Caracteristiques { get; init; }
}

public sealed class LadGalss
{
    public required string Section { get; init; }

    public string? NomLad { get; init; }

    public IReadOnlyList<string> Alias { get; init; } = [];
}

public sealed class LectureAlmaParams
{
    public IReadOnlyList<FonctionEssai> FonctionsActives { get; init; } = [];
}

public sealed class FonctionEssai
{
    public required string Section { get; init; }

    public required string Cle { get; init; }
}

public sealed class LectureVersionSauvegarde
{
    public DateTime? DateSauvegarde { get; init; }

    public DateTime DateModification { get; init; }

    public string? VersionAlmaPro { get; init; }
}

public sealed class LectureSauvegardeTxt
{
    public DateTime DateModification { get; init; }
}

public sealed class MetadonneeFichierSauvegarde
{
    public required string Nom { get; init; }

    public required string Chemin { get; init; }

    public DateTime DateModification { get; init; }

    public long Taille { get; init; }
}

public sealed class LectureMetadonneesSauvegarde
{
    public required string Dossier { get; init; }

    public IReadOnlyList<MetadonneeFichierSauvegarde> Fichiers { get; init; } = [];
}

public sealed class LectureBcbVersions
{
    public string? DateExpiration { get; init; }

    public string? DateMaj { get; init; }

    public string? DateFichiers { get; init; }

    public string? VersionDll { get; init; }

    public string? TypeAbonnement { get; init; }

    public string? CheminCtree { get; init; }

    public long? GeneratedTime { get; init; }

    public long? ErreurConnexion { get; init; }
}

public sealed class LectureBcbAction
{
    public string? VersionDate { get; init; }

    public string? UpdateDescription { get; init; }

    public long? DownloadedSize { get; init; }

    public long? FileSize { get; init; }

    public string? FileToLaunch { get; init; }
}

public enum ArchitecturePe
{
    Absente,
    Bits32,
    Bits64,
}
