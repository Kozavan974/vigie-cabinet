using System.Globalization;
using System.Text;

namespace Vigie.Core.Stockage;

/// <summary>
/// Journaux techniques de Vigie : rotation par fichiers de 1 Mo, plafond 10 Mo.
/// Aucun secret ni donnée patient.
/// </summary>
public sealed class JournalTechnique
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);
    private readonly string _dossier;
    private readonly LimitesStockage _limites;
    private readonly TimeProvider _horloge;
    private readonly object _verrou = new();

    public JournalTechnique(string dossier, LimitesStockage limites, TimeProvider horloge)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dossier);
        _dossier = dossier;
        _limites = limites;
        _horloge = horloge;
        Directory.CreateDirectory(_dossier);
    }

    public void Noter(string message)
    {
        if (string.IsNullOrWhiteSpace(message) || FiltreSecrets.TexteSembleSecret(message))
        {
            message = "Evenement technique.";
        }

        var maintenant = _horloge.GetLocalNow();
        var ligne = maintenant.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture)
            + " "
            + message.Replace('\r', ' ').Replace('\n', ' ')
            + Environment.NewLine;
        var octets = Utf8.GetBytes(ligne);

        lock (_verrou)
        {
            try
            {
                var fichier = FichierCourant(octets.Length);
                using (var flux = new FileStream(
                    fichier,
                    FileMode.Append,
                    FileAccess.Write,
                    FileShare.ReadWrite | FileShare.Delete))
                {
                    flux.Write(octets);
                    flux.Flush(flushToDisk: true);
                }

                AppliquerPlafond();
            }
            catch (Exception)
            {
                // Le journal ne doit jamais faire planter le stockage.
            }
        }
    }

    public IReadOnlyList<string> FichiersDuPlusAncien()
    {
        if (!Directory.Exists(_dossier))
        {
            return [];
        }

        return Directory.GetFiles(_dossier)
            .Select(f => new FileInfo(f))
            .OrderBy(f => f.LastWriteTimeUtc)
            .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .Select(f => f.FullName)
            .ToList();
    }

    public long TailleTotale()
    {
        if (!Directory.Exists(_dossier))
        {
            return 0;
        }

        long total = 0;
        foreach (var fichier in Directory.EnumerateFiles(_dossier))
        {
            total += new FileInfo(fichier).Length;
        }

        return total;
    }

    private string FichierCourant(int tailleLigne)
    {
        var fichiers = FichiersDuPlusAncien();
        if (fichiers.Count == 0)
        {
            return NouveauFichier();
        }

        var dernier = fichiers[^1];
        var taille = new FileInfo(dernier).Length;
        if (taille + tailleLigne > _limites.TailleFichierJournal)
        {
            return NouveauFichier();
        }

        return dernier;
    }

    private string NouveauFichier()
    {
        var nom = "journal-" + _horloge.GetUtcNow().UtcDateTime.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".log";
        var chemin = Path.Combine(_dossier, nom);
        var n = 0;
        while (File.Exists(chemin))
        {
            n++;
            chemin = Path.Combine(_dossier, Path.GetFileNameWithoutExtension(nom) + "-" + n.ToString(CultureInfo.InvariantCulture) + ".log");
        }

        return chemin;
    }

    private void AppliquerPlafond()
    {
        var fichiers = FichiersDuPlusAncien().ToList();
        var total = TailleTotale();
        var index = 0;
        while (total > _limites.PlafondJournaux && index < fichiers.Count)
        {
            var fichier = fichiers[index];
            index++;
            try
            {
                var taille = new FileInfo(fichier).Length;
                File.Delete(fichier);
                total -= taille;
            }
            catch (Exception)
            {
            }
        }
    }
}
