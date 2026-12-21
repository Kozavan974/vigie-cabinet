using System.Resources;

namespace Vigie.Texts;

public static class Textes
{
    private static readonly ResourceManager Ressources = new("Vigie.Texts.Textes", typeof(Textes).Assembly);

    public static string Lire(string cle)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cle);
        return Ressources.GetString(cle) ?? throw new InvalidOperationException(cle);
    }

    public static bool Existe(string cle)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cle);
        return Ressources.GetString(cle) is not null;
    }
}
