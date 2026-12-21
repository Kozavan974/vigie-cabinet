using System.Security.Cryptography;
using System.Text;
using Org.BouncyCastle.Crypto.Agreement.Srp;
using Org.BouncyCastle.Crypto.Digests;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Security;
using Vigie.Core.Protocole;

namespace Vigie.Core.Securite;

/// <summary>
/// SRP-6a RFC 5054, groupe 3072 bits, SHA-256, identité fixe vigie-cabinet.
/// Utilise les primitives BouncyCastle (jamais de crypto maison).
/// </summary>
public static class EchangeSrp
{
    private static readonly Srp6GroupParameters Groupe = Srp6StandardGroups.rfc5054_3072;
    private static readonly SecureRandom Alea = new();

    public static byte[] GenererSel()
    {
        var sel = new byte[16];
        Alea.NextBytes(sel);
        return sel;
    }

    public static byte[] GenererVerificateur(string codeCabinet, byte[] sel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codeCabinet);
        ArgumentNullException.ThrowIfNull(sel);
        var generateur = new Srp6VerifierGenerator();
        generateur.Init(Groupe, new Sha256Digest());
        return generateur.GenerateVerifier(
            sel,
            Encoding.UTF8.GetBytes(LimitesProtocole.IdentiteSrp),
            Encoding.UTF8.GetBytes(codeCabinet)).ToByteArrayUnsigned();
    }

    public static EtatSrpClient CreerClient(string codeCabinet)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codeCabinet);
        var digest = new Sha256Digest();
        var a = Srp6Utilities.GeneratePrivateValue(digest, Groupe.N, Groupe.G, Alea);
        var A = Groupe.G.ModPow(a, Groupe.N);
        return new EtatSrpClient(a, A.ToByteArrayUnsigned(), codeCabinet);
    }

    public static EtatSrpServeur CreerServeur(byte[] sel, byte[] verificateur)
    {
        ArgumentNullException.ThrowIfNull(sel);
        ArgumentNullException.ThrowIfNull(verificateur);
        var digest = new Sha256Digest();
        var v = new BigInteger(1, verificateur);
        var b = Srp6Utilities.GeneratePrivateValue(digest, Groupe.N, Groupe.G, Alea);
        var k = Srp6Utilities.CalculateK(digest, Groupe.N, Groupe.G);
        var B = k.Multiply(v).Mod(Groupe.N).Add(Groupe.G.ModPow(b, Groupe.N)).Mod(Groupe.N);
        return new EtatSrpServeur(b, B.ToByteArrayUnsigned(), sel, v);
    }

    public static byte[] CalculerM1Client(EtatSrpClient etat, byte[] sel, byte[] bServeur)
    {
        ArgumentNullException.ThrowIfNull(etat);
        ArgumentNullException.ThrowIfNull(sel);
        ArgumentNullException.ThrowIfNull(bServeur);
        var digest = new Sha256Digest();
        var A = new BigInteger(1, etat.A);
        var B = Srp6Utilities.ValidatePublicValue(Groupe.N, new BigInteger(1, bServeur));
        var x = Srp6Utilities.CalculateX(
            digest,
            Groupe.N,
            sel,
            Encoding.UTF8.GetBytes(LimitesProtocole.IdentiteSrp),
            Encoding.UTF8.GetBytes(etat.Code));
        var u = Srp6Utilities.CalculateU(digest, Groupe.N, A, B);
        var k = Srp6Utilities.CalculateK(digest, Groupe.N, Groupe.G);
        var exp = u.Multiply(x).Add(etat.Prive);
        var tmp = Groupe.G.ModPow(x, Groupe.N).Multiply(k).Mod(Groupe.N);
        var S = B.Subtract(tmp).Mod(Groupe.N).ModPow(exp, Groupe.N);
        var K = Srp6Utilities.CalculateKey(digest, Groupe.N, S);
        var M1 = Srp6Utilities.CalculateM1(digest, Groupe.N, A, B, S);
        etat.SecretS = S;
        etat.CleSession = K.ToByteArrayUnsigned();
        etat.M1 = M1.ToByteArrayUnsigned();
        return etat.M1;
    }

    public static bool VerifierM1EtCalculerM2(
        EtatSrpServeur etat,
        byte[] aClient,
        byte[] m1,
        out byte[] m2,
        out byte[] cleSession)
    {
        m2 = [];
        cleSession = [];
        ArgumentNullException.ThrowIfNull(etat);
        try
        {
            var digest = new Sha256Digest();
            var A = Srp6Utilities.ValidatePublicValue(Groupe.N, new BigInteger(1, aClient));
            var B = new BigInteger(1, etat.B);
            var u = Srp6Utilities.CalculateU(digest, Groupe.N, A, B);
            var S = A.Multiply(etat.Verificateur.ModPow(u, Groupe.N)).Mod(Groupe.N).ModPow(etat.Prive, Groupe.N);
            var M1calcule = Srp6Utilities.CalculateM1(digest, Groupe.N, A, B, S);
            if (!CryptographicOperations.FixedTimeEquals(M1calcule.ToByteArrayUnsigned(), m1))
            {
                return false;
            }

            var K = Srp6Utilities.CalculateKey(digest, Groupe.N, S);
            var M2 = Srp6Utilities.CalculateM2(digest, Groupe.N, A, M1calcule, S);
            m2 = M2.ToByteArrayUnsigned();
            cleSession = K.ToByteArrayUnsigned();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool VerifierM2(EtatSrpClient etat, byte[] m1, byte[] m2)
    {
        ArgumentNullException.ThrowIfNull(etat);
        if (etat.CleSession is null)
        {
            return false;
        }

        try
        {
            var digest = new Sha256Digest();
            var A = new BigInteger(1, etat.A);
            // Reconstruct S from K is not available; verify M2 with CalculateM2 needs S.
            // Client stored M1; recompute expected M2 using session from CalculerM1Client path.
            // We need S retained on client.
            if (etat.SecretS is null)
            {
                return false;
            }

            var M2calcule = Srp6Utilities.CalculateM2(
                digest,
                Groupe.N,
                A,
                new BigInteger(1, m1),
                etat.SecretS);
            return CryptographicOperations.FixedTimeEquals(M2calcule.ToByteArrayUnsigned(), m2);
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static byte[] HmacClient(ReadOnlySpan<byte> cleSession, ReadOnlySpan<byte> liaisonTls, ReadOnlySpan<byte> derAutorite, ReadOnlySpan<byte> derCsr) =>
        Hmac(cleSession, LimitesProtocole.PrefixeHmacClient, liaisonTls, EmpreinteCertificat.Sha256Octets(derAutorite), EmpreinteCertificat.Sha256Octets(derCsr));

    public static byte[] HmacServeur(ReadOnlySpan<byte> cleSession, ReadOnlySpan<byte> liaisonTls, ReadOnlySpan<byte> derAutorite, ReadOnlySpan<byte> derPoste) =>
        Hmac(cleSession, LimitesProtocole.PrefixeHmacServeur, liaisonTls, EmpreinteCertificat.Sha256Octets(derAutorite), EmpreinteCertificat.Sha256Octets(derPoste));

    public static bool HmacEgaux(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b) =>
        a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);

    public static string VersBase64(ReadOnlySpan<byte> octets) => Convert.ToBase64String(octets);

    public static byte[] DepuisBase64(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return [];
        }

        try
        {
            return Convert.FromBase64String(texte);
        }
        catch (FormatException)
        {
            return [];
        }
    }

    private static byte[] Hmac(
        ReadOnlySpan<byte> cleSession,
        string prefixe,
        ReadOnlySpan<byte> liaisonTls,
        ReadOnlySpan<byte> hash1,
        ReadOnlySpan<byte> hash2)
    {
        var prefixeOctets = Encoding.UTF8.GetBytes(prefixe);
        var message = new byte[prefixeOctets.Length + liaisonTls.Length + hash1.Length + hash2.Length];
        prefixeOctets.CopyTo(message.AsSpan(0));
        liaisonTls.CopyTo(message.AsSpan(prefixeOctets.Length));
        hash1.CopyTo(message.AsSpan(prefixeOctets.Length + liaisonTls.Length));
        hash2.CopyTo(message.AsSpan(prefixeOctets.Length + liaisonTls.Length + hash1.Length));
        return HMACSHA256.HashData(cleSession, message);
    }
}

public sealed class EtatSrpClient
{
    internal EtatSrpClient(BigInteger prive, byte[] a, string code)
    {
        Prive = prive;
        A = a;
        Code = code;
    }

    internal BigInteger Prive { get; }

    public byte[] A { get; }

    internal string Code { get; }

    public byte[]? CleSession { get; set; }

    public byte[]? M1 { get; set; }

    internal BigInteger? SecretS { get; set; }
}

public sealed class EtatSrpServeur
{
    internal EtatSrpServeur(BigInteger prive, byte[] b, byte[] sel, BigInteger verificateur)
    {
        Prive = prive;
        B = b;
        Sel = sel;
        Verificateur = verificateur;
    }

    internal BigInteger Prive { get; }

    public byte[] B { get; }

    public byte[] Sel { get; }

    internal BigInteger Verificateur { get; }
}
