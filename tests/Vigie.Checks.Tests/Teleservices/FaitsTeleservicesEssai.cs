using Vigie.Core.Faits;

namespace Vigie.Checks.Tests.Teleservices;

internal static class FaitsTeleservicesEssai
{
    public static FaitsTeleservices Base(
        string role = "posteCabinet",
        bool testsInternet = true,
        bool carteAbsente = false,
        bool pingOk = true,
        int essaisPing = 1,
        bool lecturePareFeuEchouee = false,
        bool pareFeuActif = true,
        bool sortieBloquee = false,
        int profilPareFeu = 2,
        bool serveurJoignable = true,
        string? regionFuseau = "reunion",
        bool configXmlLue = true,
        string? ntpServer = "3.africa.pool.ntp.org",
        string? ntpPortTexte = "",
        int ntpPort = 123,
        bool portHeureInvalide = false,
        bool sntpOk = true,
        string? dernierServeurHeureNtp = null,
        bool versionAlmaproChangee = false,
        string? serveurHeureConseille = null,
        string? versionAlmaver = "4.4.1.3",
        string? versionMedicalProject = "4.4.1.3",
        string? almaproMinForApCV = "4.4.0.9") => new()
    {
        Role = role,
        TestsInternet = testsInternet,
        CarteAbsente = carteAbsente,
        PingOk = pingOk,
        EssaisPing = essaisPing,
        LecturePareFeuEchouee = lecturePareFeuEchouee,
        PareFeuActif = pareFeuActif,
        SortieBloquee = sortieBloquee,
        ProfilPareFeu = profilPareFeu,
        ServeurJoignable = serveurJoignable,
        RegionFuseau = regionFuseau,
        ConfigXmlLue = configXmlLue,
        NtpServer = ntpServer,
        NtpPortTexte = ntpPortTexte,
        NtpPort = ntpPort,
        PortHeureInvalide = portHeureInvalide,
        SntpOk = sntpOk,
        DernierServeurHeureNtp = dernierServeurHeureNtp,
        VersionAlmaproChangee = versionAlmaproChangee,
        ServeurHeureConseille = serveurHeureConseille,
        VersionAlmaver = versionAlmaver,
        VersionMedicalProject = versionMedicalProject,
        AlmaproMinForApCV = almaproMinForApCV,
    };
}
