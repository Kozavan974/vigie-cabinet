namespace Vigie.Core.Canal;

/// <summary>
/// Bornes du canal nommé local. 64 Ko = 65 536 octets de JSON UTF-8.
/// </summary>
public static class LimitesCanal
{
    public const string NomProduction = "Vigie";

    public const int TailleMaxMessage = 65_536;

    public const int VersionProtocole = 1;

    public const int RejetsAvantFermeture = 10;

    public static readonly TimeSpan FenetreRejets = TimeSpan.FromMinutes(1);

    public static readonly TimeSpan DureeRefus = TimeSpan.FromMinutes(1);

    public static readonly TimeSpan DelaiReconnexionInitial = TimeSpan.FromSeconds(2);

    public static readonly TimeSpan DelaiReconnexionPlafond = TimeSpan.FromMinutes(5);
}
