using System.Globalization;

namespace Vigie.Core.Stockage;

internal sealed class MagasinCopies
{
    private readonly CheminsStockage _chemins;
    private readonly LimitesStockage _limites;
    private readonly JournalTechnique _journal;
    private readonly TimeProvider _horloge;
    private readonly CoffreSecrets _coffre;
    private readonly MagasinEtat _etat;

    public MagasinCopies(
        CheminsStockage chemins,
        LimitesStockage limites,
        JournalTechnique journal,
        TimeProvider horloge,
        CoffreSecrets coffre,
        MagasinEtat etat)
    {
        _chemins = chemins;
        _limites = limites;
        _journal = journal;
        _horloge = horloge;
        _coffre = coffre;
        _etat = etat;
    }

    public bool Enregistrer(string nomFichier, ReadOnlySpan<byte> contenu)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nomFichier);
        var nom = Path.GetFileName(nomFichier);
        if (nom.Equals("uninstall.ini", StringComparison.OrdinalIgnoreCase))
        {
            _journal.Noter("Copie refusee.");
            return false;
        }

        var cle = ObtenirCleHmac();
        if (cle is null)
        {
            _journal.Noter("Cle de copies indisponible.");
            return false;
        }

        var masque = MasquageCopies.Masquer(nom, contenu, cle);
        var dossier = Path.Combine(_chemins.Copies, CheminsStockage.AssainirNom(nom));
        Directory.CreateDirectory(dossier);
        var horodatage = _horloge.GetUtcNow().UtcDateTime.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
        var cible = CheminLibre(dossier, horodatage, Path.GetExtension(nom));
        if (!EcritureSure.EcrireAtomique(cible, masque, _journal))
        {
            return false;
        }

        LimiterVersions(dossier);
        return true;
    }

    public void Verifier()
    {
        if (!Directory.Exists(_chemins.Copies))
        {
            return;
        }

        foreach (var dossier in Directory.GetDirectories(_chemins.Copies))
        {
            foreach (var fichier in Directory.GetFiles(dossier))
            {
                if (fichier.EndsWith(EcritureSure.SuffixeIllisible, StringComparison.OrdinalIgnoreCase) ||
                    fichier.EndsWith(EcritureSure.SuffixeSauvegarde, StringComparison.OrdinalIgnoreCase) ||
                    fichier.EndsWith(EcritureSure.SuffixeTemporaire, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!Lisible(fichier))
                {
                    EcritureSure.MettreDeCote(fichier, _journal);
                }
            }
        }
    }

    public IReadOnlyList<string> Versions(string nomFichier)
    {
        var dossier = Path.Combine(_chemins.Copies, CheminsStockage.AssainirNom(Path.GetFileName(nomFichier)));
        if (!Directory.Exists(dossier))
        {
            return [];
        }

        return Directory.GetFiles(dossier)
            .Where(EstVersion)
            .Select(f => new FileInfo(f))
            .OrderBy(f => f.LastWriteTimeUtc)
            .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .Select(f => f.FullName)
            .ToList();
    }

    public string? DerniereLisible(string nomFichier)
    {
        foreach (var fichier in Versions(nomFichier).Reverse())
        {
            if (Lisible(fichier))
            {
                return fichier;
            }
        }

        return null;
    }

    private void LimiterVersions(string dossier)
    {
        var versions = Directory.GetFiles(dossier)
            .Where(EstVersion)
            .Select(f => new FileInfo(f))
            .OrderBy(f => f.LastWriteTimeUtc)
            .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        while (versions.Count > _limites.VersionsMaxParCopie)
        {
            try
            {
                versions[0].Delete();
            }
            catch (Exception)
            {
                _journal.Noter("Effacement d'une copie ancienne impossible.");
                break;
            }

            versions.RemoveAt(0);
        }
    }

    private byte[]? ObtenirCleHmac()
    {
        const string reference = "cleHmacCopies";
        const string usage = "cleHmacCopies";
        var existante = _coffre.Lire(reference, usage);
        if (existante is not null)
        {
            return existante;
        }

        var cle = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
        if (!_coffre.Enregistrer(reference, usage, cle))
        {
            return null;
        }

        var etat = _etat.Etat;
        etat.Secrets.CleHmacCopies.Present = true;
        etat.Secrets.CleHmacCopies.Reference = reference;
        _etat.Ecrire(etat);
        return cle;
    }

    private static string CheminLibre(string dossier, string horodatage, string extension)
    {
        var cible = Path.Combine(dossier, horodatage + extension);
        var n = 0;
        while (File.Exists(cible))
        {
            n++;
            cible = Path.Combine(dossier, horodatage + "-" + n.ToString(CultureInfo.InvariantCulture) + extension);
        }

        return cible;
    }

    private static bool EstVersion(string fichier)
    {
        var nom = Path.GetFileName(fichier);
        return !nom.EndsWith(EcritureSure.SuffixeIllisible, StringComparison.OrdinalIgnoreCase)
            && !nom.Contains(EcritureSure.SuffixeIllisible, StringComparison.OrdinalIgnoreCase)
            && !nom.EndsWith(EcritureSure.SuffixeSauvegarde, StringComparison.OrdinalIgnoreCase)
            && !nom.EndsWith(EcritureSure.SuffixeTemporaire, StringComparison.OrdinalIgnoreCase);
    }

    private static bool Lisible(string fichier)
    {
        try
        {
            var info = new FileInfo(fichier);
            if (!info.Exists || info.Length == 0)
            {
                return false;
            }

            var octets = EcritureSure.LireOctets(fichier, 5 * LimitesStockage.OctetsParMo, out var tropGrand);
            return !tropGrand && octets is { Length: > 0 };
        }
        catch (Exception)
        {
            return false;
        }
    }
}
