namespace Vigie.Core.Faits;

public sealed class AceFaits
{
    public required string Sid { get; init; }

    public uint Masque { get; init; }

    public bool Refuse { get; init; }

    public bool InheritOnly { get; init; }
}

public sealed class DroitsDossierFaits
{
    public bool DescripteurLu { get; init; }

    public bool DaclNulle { get; init; }

    public bool AutoriseToutLeMonde { get; init; }

    public bool AutoriseUtilisateurs { get; init; }

    public bool RefuseToutLeMonde { get; init; }

    public bool RefuseUtilisateurs { get; init; }
}

public sealed class PartageFaits
{
    public required string Nom { get; init; }

    public required string Chemin { get; init; }

    public bool Special { get; init; }

    public DroitsDossierFaits Droits { get; init; } = new();
}

public sealed class ReglePareFeuFaits
{
    public string? Nom { get; init; }

    public bool Active { get; init; }

    public int Direction { get; init; }

    public int Action { get; init; }

    public int Protocole { get; init; }

    public string? PortsLocaux { get; init; }

    public string? AdressesDistantes { get; init; }

    public string? Programme { get; init; }

    public int Profils { get; init; }
}

public sealed class DetectionDefenderFaits
{
    public string? NomMenace { get; init; }

    public DateTimeOffset? DateDetection { get; init; }

    public bool SousAlmapro { get; init; }
}

public sealed class BibliothequeFaits
{
    public required string Nom { get; init; }

    public string? VersionFichier { get; init; }
}

public sealed class FaitsAlmaPro
{
    public DateTimeOffset Maintenant { get; init; }

    public string DossierAlmapro { get; init; } = @"C:\almapro";

    public bool DossierAlmaproAccessible { get; init; }

    public bool EnumerationServicesEchouee { get; init; }

    public bool ServiceMysqlTrouve { get; init; }

    public string? NomServiceMysql { get; init; }

    public int EtatServiceMysql { get; init; }

    public int TypeDemarrageMysql { get; init; }

    public string? CheminMyIni { get; init; }

    public int PortMysql { get; init; } = AnalyseAlmaPro.PortMysqlDefaut;

    public bool PareFeuTiersActif { get; init; }

    public bool PareFeuWindowsActif { get; init; } = true;

    public int ProfilPareFeuActif { get; init; }

    public string? AdresseLocale { get; init; }

    public int PrefixeSousReseau { get; init; } = 24;

    public bool LecturePareFeuEchouee { get; init; }

    public IReadOnlyList<ReglePareFeuFaits> ReglesPareFeu { get; init; } = [];

    public bool EnumerationPartagesEchouee { get; init; }

    public IReadOnlyList<PartageFaits> Partages { get; init; } = [];

    public DroitsDossierFaits? DroitsNtfsAlmapro { get; init; }

    public string DossierBdmed { get; init; } = @"C:\BCB\BDMED";

    public bool DossierBdmedPresent { get; init; }

    public bool CheminMedUncLocalAbsent { get; init; }

    public DroitsDossierFaits? DroitsNtfsBdmed { get; init; }

    public bool AlmaProV4Present { get; init; }

    public bool LectureDefenderEchouee { get; init; }

    public IReadOnlyList<DetectionDefenderFaits> DetectionsDefender { get; init; } = [];

    public string? VersionAlmaver { get; init; }

    public string? VersionMedicalProject { get; init; }

    public bool MedicalProjectNomDeRepli { get; init; }

    public IReadOnlyList<string> FonctionsEssai { get; init; } = [];

    public string? VersionCopieProfil { get; init; }

    public int? FamilleWinDev { get; init; }

    public bool AucunWdVm { get; init; }

    public IReadOnlyList<BibliothequeFaits> BibliothequesFamille { get; init; } = [];

    public IReadOnlyList<string> FichiersFamilleManquants { get; init; } = [];

    public bool VersionsFamilleIncoherentes { get; init; }

    public bool DmpConnectPresent { get; init; }

    public bool MssConnectPresent { get; init; }

    public bool HorsPoste { get; init; }
}

public interface ISondeServiceMysql
{
    LectureServiceMysql Lire(string? cheminMyIniPrefere);
}

public sealed class LectureServiceMysql
{
    public bool EnumerationEchouee { get; init; }

    public bool Trouve { get; init; }

    public string? Nom { get; init; }

    public int Etat { get; init; }

    public int TypeDemarrage { get; init; }

    public string? CheminMyIni { get; init; }
}

public interface ISondePareFeuAlmaPro
{
    LecturePareFeuAlmaPro Lire();
}

public sealed class LecturePareFeuAlmaPro
{
    public bool Echouee { get; init; }

    public bool PareFeuTiersActif { get; init; }

    public bool PareFeuWindowsActif { get; init; } = true;

    public int ProfilActif { get; init; }

    public string? AdresseLocale { get; init; }

    public int PrefixeSousReseau { get; init; } = 24;

    public IReadOnlyList<ReglePareFeuFaits> Regles { get; init; } = [];
}

public interface ISondePartagesAlmaPro
{
    LecturePartagesAlmaPro Lire();
}

public sealed class LecturePartagesAlmaPro
{
    public bool EnumerationEchouee { get; init; }

    public IReadOnlyList<PartageFaits> Partages { get; init; } = [];
}

public interface ISondeDroitsNtfs
{
    DroitsDossierFaits Lire(string dossier);
}

public interface ISondeDefenderAlmaPro
{
    LectureDefenderAlmaPro Lire(string dossierAlmapro);
}

public sealed class LectureDefenderAlmaPro
{
    public bool Echouee { get; init; }

    public IReadOnlyList<DetectionDefenderFaits> Detections { get; init; } = [];
}

public interface ISondeBibliothequesAlmaPro
{
    LectureBibliothequesAlmaPro Lire(string dossierAlmapro, IReadOnlyList<string> fichiersReference);
}

public sealed class LectureBibliothequesAlmaPro
{
    public bool DossierAccessible { get; init; }

    public int? Famille { get; init; }

    public bool AucunWdVm { get; init; }

    public IReadOnlyList<BibliothequeFaits> FamilleCourante { get; init; } = [];

    public IReadOnlyList<string> Manquants { get; init; } = [];

    public bool VersionsIncoherentes { get; init; }

    public bool DmpConnectPresent { get; init; }

    public bool MssConnectPresent { get; init; }

    public bool AlmaProV4Present { get; init; }
}

public interface ISondeCopieProfil
{
    string? VersionCopie();
}

public interface IResolveurDossierBdmed
{
    ResolutionBdmed Resoudre(string? cheminMed);
}

public sealed class ResolutionBdmed
{
    public required string Dossier { get; init; }

    public bool Present { get; init; }

    public bool UncLocalAbsent { get; init; }
}

public interface ISourceFaitsAlmaPro
{
    FaitsAlmaPro Lire();

    FaitsAlmaPro Lire(Cout cout) => Lire();
}

public sealed class SourceFaitsAlmaProFixe : ISourceFaitsAlmaPro
{
    private readonly FaitsAlmaPro _faits;

    public SourceFaitsAlmaProFixe(FaitsAlmaPro faits)
    {
        _faits = faits;
    }

    public FaitsAlmaPro Lire() => _faits;

    public FaitsAlmaPro Lire(Cout cout) => _faits;
}
