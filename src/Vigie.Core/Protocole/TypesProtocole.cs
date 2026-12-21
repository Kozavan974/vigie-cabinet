namespace Vigie.Core.Protocole;

/// <summary>
/// Types de messages du protocole entre postes (jalon 1.5).
/// </summary>
public static class TypesProtocole
{
    public const string Ouverture = "ouverture";

    public const string OuvertureReponse = "ouverture.reponse";

    public const string RefusVersion = "refus.version";

    public const string AppairageClient = "appairage.client";

    public const string AppairageServeur = "appairage.serveur";

    public const string AppairagePreuve = "appairage.preuve";

    public const string AppairageResultat = "appairage.resultat";

    public const string AppairageRefus = "appairage.refus";

    public const string CertificatDemande = "certificat.demande";

    public const string CertificatReponse = "certificat.reponse";

    public const string Depart = "depart";

    public const string Presence = "presence";

    public const string PresenceReponse = "presence.reponse";

    public const string Veille = "veille";

    public const string Arret = "arret";

    public const string CabinetEtat = "cabinet.etat";

    public static bool EstAppairage(string? type) => type is
        AppairageClient or AppairageServeur or AppairagePreuve or AppairageResultat or AppairageRefus;

    public static bool EstConnu(string? type) => type is
        Ouverture or OuvertureReponse or RefusVersion
        or AppairageClient or AppairageServeur or AppairagePreuve or AppairageResultat or AppairageRefus
        or CertificatDemande or CertificatReponse or Depart
        or Presence or PresenceReponse or Veille or Arret or CabinetEtat;
}
