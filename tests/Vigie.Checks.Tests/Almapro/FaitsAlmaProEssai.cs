using Vigie.Core.Faits;

namespace Vigie.Checks.Tests.Almapro;

internal static class FaitsAlmaProEssai
{
    public static DroitsDossierFaits DroitsOk() => new()
    {
        DescripteurLu = true,
        AutoriseToutLeMonde = true,
    };

    public static ReglePareFeuFaits RegleOk(
        string? adresses = "*",
        string? ports = "3306",
        string? programme = null) => new()
    {
        Nom = "almapro (entrée TCP)",
        Active = true,
        Direction = AnalyseAlmaPro.DirectionEntree,
        Action = AnalyseAlmaPro.ActionAutoriser,
        Protocole = AnalyseAlmaPro.ProtocoleTcp,
        PortsLocaux = ports,
        AdressesDistantes = adresses,
        Programme = programme,
        Profils = 2,
    };

    public static FaitsAlmaPro Base(
        bool enumerationServicesEchouee = false,
        bool serviceMysqlTrouve = true,
        int etatMysql = AnalyseAlmaPro.EtatRunning,
        int demarrageMysql = AnalyseAlmaPro.DemarrageAuto,
        bool pareFeuTiers = false,
        bool pareFeuWindows = true,
        bool lecturePareFeuEchouee = false,
        IReadOnlyList<ReglePareFeuFaits>? regles = null,
        bool enumerationPartagesEchouee = false,
        IReadOnlyList<PartageFaits>? partages = null,
        DroitsDossierFaits? droitsAlmapro = null,
        DroitsDossierFaits? droitsBdmed = null,
        bool dossierBdmedPresent = true,
        bool cheminMedUncLocalAbsent = false,
        bool almaProV4Present = true,
        bool lectureDefenderEchouee = false,
        IReadOnlyList<DetectionDefenderFaits>? detections = null,
        bool dossierAccessible = true,
        bool aucunWdVm = false,
        int? famille = 300,
        IReadOnlyList<string>? manquants = null,
        bool versionsIncoherentes = false,
        bool dmp = true,
        bool mss = true,
        string? version = "4.4.1.3")
    {
        var dossier = @"C:\almapro";
        var bdmed = @"C:\BCB\BDMED";
        return new FaitsAlmaPro
        {
            DossierAlmapro = dossier,
            DossierAlmaproAccessible = dossierAccessible,
            EnumerationServicesEchouee = enumerationServicesEchouee,
            ServiceMysqlTrouve = serviceMysqlTrouve,
            NomServiceMysql = "MySQL",
            EtatServiceMysql = etatMysql,
            TypeDemarrageMysql = demarrageMysql,
            PortMysql = 3306,
            PareFeuTiersActif = pareFeuTiers,
            PareFeuWindowsActif = pareFeuWindows,
            ProfilPareFeuActif = 2,
            AdresseLocale = "192.168.1.10",
            PrefixeSousReseau = 24,
            LecturePareFeuEchouee = lecturePareFeuEchouee,
            ReglesPareFeu = regles ?? [RegleOk()],
            EnumerationPartagesEchouee = enumerationPartagesEchouee,
            Partages = partages ??
            [
                new PartageFaits { Nom = "almapro", Chemin = dossier, Droits = DroitsOk() },
                new PartageFaits { Nom = "BDMED", Chemin = bdmed, Droits = DroitsOk() },
            ],
            DroitsNtfsAlmapro = droitsAlmapro ?? DroitsOk(),
            DossierBdmed = bdmed,
            DossierBdmedPresent = dossierBdmedPresent,
            CheminMedUncLocalAbsent = cheminMedUncLocalAbsent,
            DroitsNtfsBdmed = droitsBdmed ?? DroitsOk(),
            AlmaProV4Present = almaProV4Present,
            LectureDefenderEchouee = lectureDefenderEchouee,
            DetectionsDefender = detections ?? [],
            VersionAlmaver = version,
            VersionMedicalProject = version,
            FamilleWinDev = famille,
            AucunWdVm = aucunWdVm,
            FichiersFamilleManquants = manquants ?? [],
            VersionsFamilleIncoherentes = versionsIncoherentes,
            DmpConnectPresent = dmp,
            MssConnectPresent = mss,
        };
    }
}
