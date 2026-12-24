namespace Vigie.Service.Installation;

/// <summary>
/// Constantes d’installation. Récupération SCM : 3 redémarrages après 60 s,
/// remise à zéro du compteur après 86 400 s.
/// </summary>
public static class LimitesInstallation
{
    public const string NomService = "Vigie";

    public const string NomAfficheService = "Vigie";

    public const string CompteLocalSystem = "LocalSystem";

    public const string NomValeurRun = "Vigie";

    public const int RecuperationDelaiSecondes = 60;

    public const int RecuperationResetSecondes = 86_400;

    public const int RecuperationNombreActions = 3;

    public static readonly TimeSpan IntervalleVerification = TimeSpan.FromHours(24);

    public static readonly TimeSpan DelaiSondeCanal = TimeSpan.FromSeconds(8);

    public static string DossierProgrammeParDefaut =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Vigie");

    public static string DossierMisDeCoteParDefaut =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Vigie-fichiers-mis-de-cote");

    public static string DossierRapportsParDefaut =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Vigie",
            "Rapports");
}
