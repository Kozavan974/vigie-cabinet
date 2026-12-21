using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Vigie.Core.Stockage;

internal sealed class MagasinHistorique
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);
    private readonly CheminsStockage _chemins;
    private readonly LimitesStockage _limites;
    private readonly JournalTechnique _journal;
    private readonly TimeProvider _horloge;

    public MagasinHistorique(
        CheminsStockage chemins,
        LimitesStockage limites,
        JournalTechnique journal,
        TimeProvider horloge)
    {
        _chemins = chemins;
        _limites = limites;
        _journal = journal;
        _horloge = horloge;
    }

    public bool Ajouter(LigneHistorique ligne, string fuseau)
    {
        ArgumentNullException.ThrowIfNull(ligne);
        if (!ligne.EstValide())
        {
            _journal.Noter("Ligne d'historique refusee : hors schema.");
            return false;
        }

        if (ligne.Heure == default)
        {
            ligne.Heure = _horloge.GetLocalNow();
        }

        var json = JsonSerializer.Serialize(ligne, OptionsJson.Compactes);
        if (json.Contains('\n') || json.Contains('\r'))
        {
            _journal.Noter("Ligne d'historique refusee : retour a la ligne.");
            return false;
        }

        if (FiltreSecrets.LigneInterdite(json))
        {
            _journal.Noter("Ligne d'historique refusee.");
            return false;
        }

        var octets = Utf8.GetBytes(json);
        if (octets.Length > _limites.TailleMaxLigneHistorique)
        {
            _journal.Noter("Ligne d'historique refusee : trop grande.");
            return false;
        }

        var fichier = FichierDuMois(ligne.Heure, fuseau);
        Directory.CreateDirectory(_chemins.Historique);
        long tailleAvant = File.Exists(fichier) ? new FileInfo(fichier).Length : 0;
        try
        {
            using (var flux = new FileStream(
                fichier,
                FileMode.Append,
                FileAccess.Write,
                FileShare.ReadWrite | FileShare.Delete))
            {
                flux.Write(octets);
                flux.Write("\n"u8);
                flux.Flush(flushToDisk: true);
            }

            return true;
        }
        catch (Exception)
        {
            _journal.Noter("Ajout d'historique impossible.");
            try
            {
                if (File.Exists(fichier))
                {
                    using var flux = new FileStream(fichier, FileMode.Open, FileAccess.Write, FileShare.Read);
                    flux.SetLength(tailleAvant);
                    flux.Flush(flushToDisk: true);
                }
            }
            catch (Exception)
            {
            }

            return false;
        }
    }

    public IReadOnlyList<LigneHistorique> LireTout()
    {
        var lignes = new List<LigneHistorique>();
        if (!Directory.Exists(_chemins.Historique))
        {
            return lignes;
        }

        foreach (var fichier in Directory.GetFiles(_chemins.Historique, "*.jsonl").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            lignes.AddRange(LireFichier(fichier));
        }

        return lignes;
    }

    public IReadOnlyList<LigneHistorique> LireFichier(string fichier)
    {
        var resultat = new List<LigneHistorique>();
        if (!File.Exists(fichier))
        {
            return resultat;
        }

        string texte;
        try
        {
            using var flux = new FileStream(
                fichier,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            using var lecteur = new StreamReader(flux, Utf8, detectEncodingFromByteOrderMarks: true);
            texte = lecteur.ReadToEnd();
        }
        catch (Exception)
        {
            _journal.Noter("Lecture d'historique impossible.");
            return resultat;
        }

        var termineParFinDeLigne = texte.EndsWith('\n');
        var brutes = texte.Split('\n');
        for (var i = 0; i < brutes.Length; i++)
        {
            var brute = brutes[i].TrimEnd('\r');
            if (brute.Length == 0)
            {
                continue;
            }

            var derniere = i == brutes.Length - 1;
            if (!EssayerLire(brute, out var ligne))
            {
                if (derniere && !termineParFinDeLigne)
                {
                    continue;
                }

                _journal.Noter("Ligne d'historique illisible ignoree.");
                continue;
            }

            resultat.Add(ligne);
        }

        return resultat;
    }

    public void EffacerExpire(string fuseau)
    {
        if (!Directory.Exists(_chemins.Historique))
        {
            return;
        }

        var maintenant = MaintenantCabinet(fuseau);
        var limite = new DateTime(maintenant.Year, maintenant.Month, 1).AddMonths(1 - _limites.ConservationHistoriqueMois);
        foreach (var fichier in Directory.GetFiles(_chemins.Historique, "*.jsonl"))
        {
            var nom = Path.GetFileNameWithoutExtension(fichier);
            if (!DateTime.TryParseExact(nom, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var mois))
            {
                continue;
            }

            if (mois < limite)
            {
                try
                {
                    File.Delete(fichier);
                    _journal.Noter("Historique hors conservation efface.");
                }
                catch (Exception)
                {
                    _journal.Noter("Effacement d'historique impossible.");
                }
            }
        }
    }

    public string FichierDuMois(DateTimeOffset heure, string fuseau)
    {
        var local = Convertir(heure, fuseau);
        return Path.Combine(_chemins.Historique, local.ToString("yyyy-MM", CultureInfo.InvariantCulture) + ".jsonl");
    }

    private DateTimeOffset MaintenantCabinet(string fuseau) => Convertir(_horloge.GetUtcNow(), fuseau);

    private static DateTimeOffset Convertir(DateTimeOffset heure, string fuseau)
    {
        try
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById(fuseau);
            return TimeZoneInfo.ConvertTime(heure, zone);
        }
        catch (Exception)
        {
            return heure.ToLocalTime();
        }
    }

    private static bool EssayerLire(string json, out LigneHistorique ligne)
    {
        ligne = new LigneHistorique();
        try
        {
            if (FiltreSecrets.LigneInterdite(json))
            {
                return false;
            }

            var lu = JsonSerializer.Deserialize<LigneHistorique>(json, OptionsJson.Compactes);
            if (lu is null || !lu.EstValide())
            {
                return false;
            }

            ligne = lu;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
