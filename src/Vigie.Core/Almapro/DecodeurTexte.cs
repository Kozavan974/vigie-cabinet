using System.Text;

namespace Vigie.Core.Almapro;

/// <summary>
/// Encodage commun : BOM UTF-8, UTF-8 strict, sinon Windows-1252.
/// </summary>
internal static class DecodeurTexte
{
    private static readonly object VerrouFournisseur = new();
    private static bool _fournisseurEnregistre;

    public static string Decoder(ReadOnlySpan<byte> octets)
    {
        if (octets.Length >= 3 && octets[0] == 0xEF && octets[1] == 0xBB && octets[2] == 0xBF)
        {
            return Encoding.UTF8.GetString(octets[3..]);
        }

        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        try
        {
            return utf8.GetString(octets);
        }
        catch (DecoderFallbackException)
        {
            return Windows1252().GetString(octets);
        }
    }

    public static Encoding Windows1252()
    {
        EnregistrerFournisseur();
        return Encoding.GetEncoding(1252);
    }

    public static void EnregistrerFournisseur()
    {
        if (_fournisseurEnregistre)
        {
            return;
        }

        lock (VerrouFournisseur)
        {
            if (_fournisseurEnregistre)
            {
                return;
            }

            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            _fournisseurEnregistre = true;
        }
    }
}
