namespace Vigie.Core.Canal;

/// <summary>
/// Types branchés aux jalons 1.3, 1.4 et 2.2. Les autres types de canal-local.md restent inconnus.
/// </summary>
public static class TypesCanal
{
    public const string EtatLire = "etat.lire";

    public const string EtatLireReponse = "etat.lire.reponse";

    public const string PostesLire = "postes.lire";

    public const string PostesLireReponse = "postes.lire.reponse";

    public const string VerificationLancer = "verification.lancer";

    public const string VerificationLancerReponse = "verification.lancer.reponse";

    public const string ReparationAdmin = "reparation.admin";

    public const string ReparationAdminReponse = "reparation.admin.reponse";

    public const string ExtinctionDecision = "extinction.decision";

    public const string ExtinctionDecisionReponse = "extinction.decision.reponse";

    public const string SessionInactiviteLire = "session.inactivite.lire";

    public const string SessionInactiviteLireReponse = "session.inactivite.lire.reponse";

    public const string SessionControle = "session.controle";

    public const string SessionControleReponse = "session.controle.reponse";

    public static bool EstDemandeJ13(string? type) => type is
        EtatLire or PostesLire or VerificationLancer or ReparationAdmin or ExtinctionDecision;

    public static bool EstReponseSessionInactivite(string? type) =>
        type is SessionInactiviteLireReponse;

    public static bool EstReponseSessionControle(string? type) =>
        type is SessionControleReponse;

    public static bool EstCodeSessionControle(string? code) =>
        code is "NET-08" or "BCB-05" or "NET-09" or "BPR-11" or "BPR-12" or "SYS-15";

    public static bool EstNiveau3(string? type) => type is ReparationAdmin;

    public static bool EstActionSession(string? type) => type is ExtinctionDecision;

    public static string TypeReponse(string typeDemande) => typeDemande + ".reponse";
}
