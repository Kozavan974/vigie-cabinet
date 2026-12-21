namespace Vigie.Core.Protocole;

/// <summary>
/// Bornes du protocole entre postes (distinctes du canal nommé local).
/// </summary>
public static class LimitesProtocole
{
    public const int PortTcp = 47851;

    public const int PortUdp = 47852;

    /// <summary>1 Mo = 1 048 576 octets de JSON UTF-8 (hors préfixe de longueur).</summary>
    public const int TailleMaxJson = 1_048_576;

    public const int TailleMaxDecouverteUdp = 512;

    public const int VersionCourante = 1;

    public const int RejetsAvantFermeture = 10;

    public static readonly TimeSpan FenetreRejets = TimeSpan.FromSeconds(60);

    public static readonly TimeSpan DelaiReconnexionInitial = TimeSpan.FromSeconds(2);

    public static readonly TimeSpan DelaiReconnexionPlafond = TimeSpan.FromMinutes(5);

    public static readonly TimeSpan PresenceIntervalle = TimeSpan.FromSeconds(30);

    public static readonly TimeSpan PresenceDelaiAllume = TimeSpan.FromSeconds(90);

    public static readonly TimeSpan ServeurInjoignableApres = TimeSpan.FromSeconds(90);

    public static readonly TimeSpan VeilleArretAttenteMax = TimeSpan.FromSeconds(2);

    public static readonly TimeSpan CabinetEtatCoalesce = TimeSpan.FromSeconds(5);

    public static readonly TimeSpan FenetreAppairageInstallation = TimeSpan.FromHours(1);

    public static readonly TimeSpan FenetreAppairageAjout = TimeSpan.FromMinutes(15);

    public const int EssaisAppairageMax = 5;

    public const int ValiditeCertificatAnnees = 5;

    public const int RenouvellementJoursAvant = 32;

    public const string IdentiteSrp = "vigie-cabinet";

    public const string PrefixeHmacClient = "vigie-appairage-client-v1";

    public const string PrefixeHmacServeur = "vigie-appairage-serveur-v1";

    public const string UsageVerificateurSrp = "verificateurSrp";

    public const string UsageCodeCabinet = "codeCabinet";

    public const string ReferenceVerificateurSrp = "verificateurSrp";

    public const string ReferenceCodeCabinet = "codeCabinet";

    public const string NomReglePareFeuTcp = "Vigie TCP 47851";

    public const string NomReglePareFeuUdp = "Vigie UDP 47852";

    public const string NomReglePareFeuAppairage = "Vigie appairage Tailscale";

    public const string PlageTailscaleAppairage = "100.64.0.0/10";
}
