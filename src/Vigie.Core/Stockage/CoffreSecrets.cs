using System.Security.Cryptography;
using System.Text;

namespace Vigie.Core.Stockage;

/// <summary>
/// Secrets DPAPI (portée machine) dans secrets\&lt;reference&gt;.bin.
/// </summary>
public sealed class CoffreSecrets
{
    private readonly CheminsStockage _chemins;
    private readonly JournalTechnique _journal;

    internal CoffreSecrets(CheminsStockage chemins, JournalTechnique journal)
    {
        _chemins = chemins;
        _journal = journal;
        CheminsStockage.CreerDossierSiAccessible(_chemins.Secrets);
    }

    public bool Enregistrer(string reference, string usage, ReadOnlySpan<byte> secret)
    {
        if (!ReferenceValide(reference) || string.IsNullOrWhiteSpace(usage) || secret.IsEmpty)
        {
            _journal.Noter("Enregistrement de secret refuse.");
            return false;
        }

        try
        {
            var chiffre = ProtectedData.Protect(
                secret.ToArray(),
                Encoding.UTF8.GetBytes(usage),
                DataProtectionScope.LocalMachine);
            var chemin = Chemin(reference);
            return EcritureSure.EcrireAtomique(chemin, chiffre, _journal);
        }
        catch (Exception)
        {
            _journal.Noter("Chiffrement du secret impossible.");
            return false;
        }
    }

    public byte[]? Lire(string reference, string usage)
    {
        if (!ReferenceValide(reference) || string.IsNullOrWhiteSpace(usage))
        {
            return null;
        }

        var chemin = Chemin(reference);
        var octets = EcritureSure.LireOctets(chemin, LimitesStockage.OctetsParMo, out _);
        if (octets is null)
        {
            return null;
        }

        try
        {
            return ProtectedData.Unprotect(
                octets,
                Encoding.UTF8.GetBytes(usage),
                DataProtectionScope.LocalMachine);
        }
        catch (Exception)
        {
            _journal.Noter("Dechiffrement du secret impossible.");
            return null;
        }
    }

    public bool Existe(string reference) =>
        ReferenceValide(reference) && File.Exists(Chemin(reference));

    internal string Chemin(string reference) =>
        Path.Combine(_chemins.Secrets, reference + ".bin");

    internal static bool ReferenceValide(string reference)
    {
        if (string.IsNullOrWhiteSpace(reference) || reference.Length > 80)
        {
            return false;
        }

        foreach (var c in reference)
        {
            if (!char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_')
            {
                return false;
            }
        }

        return true;
    }
}
