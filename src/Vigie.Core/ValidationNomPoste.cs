namespace Vigie.Core;

/// <summary>
/// Noms de postes : 40 caractères au plus, lettres, chiffres, espaces et tirets.
/// </summary>
public static class ValidationNomPoste
{
    public const int LongueurMax = 40;

    public static bool EstValide(string? nom)
    {
        if (string.IsNullOrWhiteSpace(nom) || nom.Length > LongueurMax)
        {
            return false;
        }

        foreach (var c in nom)
        {
            if (char.IsLetterOrDigit(c) || c is ' ' or '-')
            {
                continue;
            }

            return false;
        }

        return true;
    }
}
