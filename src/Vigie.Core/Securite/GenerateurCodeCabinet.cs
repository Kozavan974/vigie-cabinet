using System.Security.Cryptography;
using System.Text;

namespace Vigie.Core.Securite;

/// <summary>
/// Code cabinet : deux lettres (sans I ni O) et quatre chiffres, ex. KQ-4821.
/// </summary>
public static class GenerateurCodeCabinet
{
    private const string Lettres = "ABCDEFGHJKLMNPQRSTUVWXYZ";

    public static string Generer()
    {
        Span<char> chars = stackalloc char[7];
        chars[0] = Lettres[RandomNumberGenerator.GetInt32(Lettres.Length)];
        chars[1] = Lettres[RandomNumberGenerator.GetInt32(Lettres.Length)];
        chars[2] = '-';
        for (var i = 0; i < 4; i++)
        {
            chars[3 + i] = (char)('0' + RandomNumberGenerator.GetInt32(10));
        }

        return new string(chars);
    }

    public static string Normaliser(string? code) =>
        string.IsNullOrWhiteSpace(code) ? "" : code.Trim().ToUpperInvariant();

    public static bool EstValide(string? code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != 7 || code[2] != '-')
        {
            return false;
        }

        if (!EstLettreAutorisee(code[0]) || !EstLettreAutorisee(code[1]))
        {
            return false;
        }

        for (var i = 3; i < 7; i++)
        {
            if (code[i] is < '0' or > '9')
            {
                return false;
            }
        }

        return true;
    }

    public static byte[] OctetsUtf8(string code) => Encoding.UTF8.GetBytes(code);

    private static bool EstLettreAutorisee(char c) =>
        c is (>= 'A' and <= 'H') or (>= 'J' and <= 'N') or (>= 'P' and <= 'Z');
}
