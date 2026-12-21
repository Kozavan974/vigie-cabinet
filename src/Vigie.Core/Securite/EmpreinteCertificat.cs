using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Vigie.Core.Securite;

public static class EmpreinteCertificat
{
    public static string Sha256Hex(X509Certificate2 certificat)
    {
        ArgumentNullException.ThrowIfNull(certificat);
        return Sha256Hex(certificat.RawData);
    }

    public static string Sha256Hex(ReadOnlySpan<byte> der)
    {
        var hash = SHA256.HashData(der);
        var sb = new StringBuilder(hash.Length * 2);
        foreach (var b in hash)
        {
            sb.Append(b.ToString("x2"));
        }

        return sb.ToString();
    }

    public static byte[] Sha256Octets(ReadOnlySpan<byte> der) => SHA256.HashData(der);
}
