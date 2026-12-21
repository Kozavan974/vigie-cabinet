namespace Vigie.Core.Protocole;

/// <summary>
/// États de présence affichés (valeurs JSON du protocole).
/// </summary>
public static class EtatsPresence
{
    public const string Allume = "allume";

    public const string Veille = "veille";

    public const string Eteint = "eteint";

    public const string Injoignable = "injoignable";

    public static bool EstConnu(string? etat) => etat is Allume or Veille or Eteint or Injoignable;
}
