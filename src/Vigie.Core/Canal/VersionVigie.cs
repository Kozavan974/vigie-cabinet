namespace Vigie.Core.Canal;

/// <summary>
/// Version lue à l’exécution (fabrication), jamais saisie à la main.
/// </summary>
public static class VersionVigie
{
    public static string Courante => IdentiteFabricationVigie.Production.Version;
}
