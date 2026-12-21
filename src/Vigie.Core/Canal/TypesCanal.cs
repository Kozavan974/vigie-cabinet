namespace Vigie.Core.Canal;

/// <summary>
/// Types branchés au jalon 1.3. Les autres types de canal-local.md restent inconnus.
/// </summary>
public static class TypesCanal
{
    public const string EtatLire = "etat.lire";

    public const string EtatLireReponse = "etat.lire.reponse";

    public const string VerificationLancer = "verification.lancer";

    public const string VerificationLancerReponse = "verification.lancer.reponse";

    public const string ReparationAdmin = "reparation.admin";

    public const string ReparationAdminReponse = "reparation.admin.reponse";

    public const string ExtinctionDecision = "extinction.decision";

    public const string ExtinctionDecisionReponse = "extinction.decision.reponse";

    public static bool EstDemandeJ13(string? type) => type is
        EtatLire or VerificationLancer or ReparationAdmin or ExtinctionDecision;

    public static bool EstNiveau3(string? type) => type is ReparationAdmin;

    public static bool EstActionSession(string? type) => type is ExtinctionDecision;

    public static string TypeReponse(string typeDemande) => typeDemande + ".reponse";
}
