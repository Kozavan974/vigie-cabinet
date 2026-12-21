using System.Globalization;

namespace Vigie.Core.Stockage;

internal sealed class BudgetDonnees
{
    private readonly CheminsStockage _chemins;
    private readonly LimitesStockage _limites;
    private readonly JournalTechnique _journal;
    private readonly MagasinResultats _resultats;
    private readonly TimeProvider _horloge;
    private bool _informationDejaSignalee;

    public BudgetDonnees(
        CheminsStockage chemins,
        LimitesStockage limites,
        JournalTechnique journal,
        MagasinResultats resultats,
        TimeProvider horloge)
    {
        _chemins = chemins;
        _limites = limites;
        _journal = journal;
        _resultats = resultats;
        _horloge = horloge;
    }

    public ResultatBudget Controler()
    {
        var taille = Mesurer();
        if (taille < _limites.SeuilOctets)
        {
            return new ResultatBudget(taille, seuilAtteint: false, informationPlafond: false, []);
        }

        var effacements = new List<string>();
        EffacerJournaux(effacements);
        taille = Mesurer();
        if (taille >= _limites.SeuilOctets)
        {
            EffacerCopies(effacements);
            taille = Mesurer();
        }

        if (taille >= _limites.SeuilOctets)
        {
            EffacerResultatsAnciens(effacements);
            taille = Mesurer();
        }

        var information = false;
        if (taille >= _limites.SeuilOctets)
        {
            _resultats.NeGarderQueDerniers();
            taille = Mesurer();
            information = true;
            if (!_informationDejaSignalee)
            {
                _journal.Noter("Plafond de donnees encore depasse : historique de 12 mois conserve.");
                _informationDejaSignalee = true;
            }
        }

        return new ResultatBudget(taille, seuilAtteint: true, information, effacements);
    }

    public long Mesurer()
    {
        if (!Directory.Exists(_chemins.Racine))
        {
            return 0;
        }

        long total = 0;
        foreach (var fichier in Directory.EnumerateFiles(_chemins.Racine, "*", SearchOption.AllDirectories))
        {
            if (CheminsStockage.EstRegistre(fichier))
            {
                continue;
            }

            try
            {
                total += new FileInfo(fichier).Length;
            }
            catch (Exception)
            {
            }
        }

        return total;
    }

    private void EffacerJournaux(List<string> effacements)
    {
        foreach (var fichier in _journal.FichiersDuPlusAncien())
        {
            if (Mesurer() < _limites.SeuilOctets)
            {
                return;
            }

            try
            {
                File.Delete(fichier);
                effacements.Add("journal");
            }
            catch (Exception)
            {
            }
        }
    }

    private void EffacerCopies(List<string> effacements)
    {
        if (!Directory.Exists(_chemins.Copies))
        {
            return;
        }

        var candidates = new List<FileInfo>();
        foreach (var dossier in Directory.GetDirectories(_chemins.Copies))
        {
            var versions = Directory.GetFiles(dossier)
                .Where(f => !f.Contains(EcritureSure.SuffixeIllisible, StringComparison.OrdinalIgnoreCase))
                .Select(f => new FileInfo(f))
                .OrderBy(f => f.LastWriteTimeUtc)
                .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (versions.Count <= 1)
            {
                continue;
            }

            candidates.AddRange(versions.Take(versions.Count - 1));
        }

        foreach (var fichier in candidates.OrderBy(f => f.LastWriteTimeUtc).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (Mesurer() < _limites.SeuilOctets)
            {
                return;
            }

            try
            {
                fichier.Delete();
                effacements.Add("copie");
            }
            catch (Exception)
            {
            }
        }
    }

    private void EffacerResultatsAnciens(List<string> effacements)
    {
        var limite = DateOnly.FromDateTime(_horloge.GetLocalNow().DateTime).AddDays(-_limites.ConservationResultatsJours);
        var fichiers = _resultats.FichiersDates()
            .Select(f => new FileInfo(f))
            .OrderBy(f => f.LastWriteTimeUtc)
            .ToList();
        foreach (var fichier in fichiers)
        {
            if (Mesurer() < _limites.SeuilOctets)
            {
                return;
            }

            var nom = Path.GetFileNameWithoutExtension(fichier.Name);
            if (!DateOnly.TryParseExact(nom, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var jour))
            {
                continue;
            }

            if (jour >= limite)
            {
                continue;
            }

            try
            {
                fichier.Delete();
                effacements.Add("resultat");
            }
            catch (Exception)
            {
            }
        }
    }
}
