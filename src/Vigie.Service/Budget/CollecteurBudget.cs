using System.Globalization;
using Vigie.Core.Budget;
using Vigie.Core.Stockage;

namespace Vigie.Service.Budget;

/// <summary>
/// Relevé périodique léger. Journal seulement en cas de dépassement ou de résumé 24 h.
/// </summary>
public sealed class CollecteurBudget : IDisposable
{
    private readonly ISondeMetriquesBudget _sonde;
    private readonly MagasinVigie _magasin;
    private readonly TimeProvider _horloge;
    private readonly TimeSpan _delaiInitial;
    private readonly TimeSpan _intervalle;
    private readonly TimeSpan _intervalleResume;
    private readonly object _verrou = new();
    private CancellationTokenSource? _annulation;
    private Task? _tache;
    private ReleveBudget? _dernier;
    private ReleveBudget? _precedent;
    private DateTimeOffset? _dernierJournalDepassement;
    private DateTimeOffset? _dernierResume;
    private bool _repliMemoireSignale;
    private bool _dispose;

    public CollecteurBudget(
        ISondeMetriquesBudget sonde,
        MagasinVigie magasin,
        TimeProvider horloge,
        TimeSpan delaiInitial,
        TimeSpan? intervalle = null,
        TimeSpan? intervalleResume = null)
    {
        _sonde = sonde;
        _magasin = magasin;
        _horloge = horloge;
        _delaiInitial = delaiInitial < TimeSpan.Zero ? TimeSpan.Zero : delaiInitial;
        _intervalle = intervalle ?? LimitesBudget.IntervalleService;
        _intervalleResume = intervalleResume ?? LimitesBudget.IntervalleResumeJournal;
    }

    public ReleveBudget? DernierReleve
    {
        get
        {
            lock (_verrou)
            {
                return _dernier;
            }
        }
    }

    public void Demarrer()
    {
        ObjectDisposedException.ThrowIf(_dispose, this);
        if (_tache is not null)
        {
            return;
        }

        _annulation = new CancellationTokenSource();
        _tache = BoucleAsync(_annulation.Token);
    }

    public void Dispose()
    {
        if (_dispose)
        {
            return;
        }

        _dispose = true;
        try
        {
            _annulation?.Cancel();
        }
        catch (Exception)
        {
        }

        _annulation?.Dispose();
    }

    internal void ReleverUneFois()
    {
        FaitsBudget faits;
        try
        {
            faits = _sonde.Lire();
        }
        catch (Exception)
        {
            _magasin.Journal.Noter("Releve budget incomplet.");
            return;
        }

        ReleveBudget releve;
        lock (_verrou)
        {
            releve = EvaluateurBudget.Evaluer(faits, _precedent);
            _precedent = releve;
            _dernier = releve;
        }

        Consigner(releve);
    }

    private async Task BoucleAsync(CancellationToken jeton)
    {
        try
        {
            if (_delaiInitial > TimeSpan.Zero)
            {
                await Task.Delay(_delaiInitial, _horloge, jeton).ConfigureAwait(false);
            }

            while (!jeton.IsCancellationRequested)
            {
                ReleverUneFois();
                await Task.Delay(_intervalle, _horloge, jeton).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (jeton.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
            _magasin.Journal.Noter("Collecteur budget interrompu.");
        }
    }

    private void Consigner(ReleveBudget releve)
    {
        if (string.Equals(releve.MethodeMemoire, MethodeMemoireBudget.RepliPrivateBytes, StringComparison.Ordinal)
            && !_repliMemoireSignale)
        {
            _magasin.Journal.Noter("Budget memoire : repli sur les octets prives.");
            _repliMemoireSignale = true;
        }

        var maintenant = _horloge.GetLocalNow();
        if (releve.AUnDepassement)
        {
            var tropTot = _dernierJournalDepassement is DateTimeOffset dernier
                && maintenant - dernier < _intervalleResume;
            if (!tropTot)
            {
                _magasin.Journal.Noter(LigneDepassement(releve));
                _dernierJournalDepassement = maintenant;
            }
        }
        else
        {
            _dernierJournalDepassement = null;
        }

        if (_dernierResume is null)
        {
            _dernierResume = maintenant;
            return;
        }

        if (maintenant - _dernierResume >= _intervalleResume)
        {
            _magasin.Journal.Noter(LigneResume(releve));
            _dernierResume = maintenant;
        }
    }

    private static string LigneDepassement(ReleveBudget releve)
    {
        var parties = new List<string> { "Budget depasse" };
        if (releve.EtatMemoireService == EtatIndicateurBudget.Depasse)
        {
            parties.Add("service " + Mo(releve.MemoireServiceMo));
        }

        if (releve.EtatMemoireIcone == EtatIndicateurBudget.Depasse)
        {
            parties.Add("icone " + Mo(releve.MemoireIconeMo));
        }

        if (releve.EtatDisque is EtatIndicateurBudget.Alerte or EtatIndicateurBudget.Depasse)
        {
            parties.Add("donnees " + Mo(releve.DisqueDonneesMo));
        }

        if (releve.EtatProcesseur == EtatIndicateurBudget.Depasse)
        {
            parties.Add(
                "processeur "
                + (releve.ProcesseurPourcent ?? 0).ToString("0.###", CultureInfo.InvariantCulture)
                + " %");
        }

        parties.Add(releve.MethodeMemoire);
        return string.Join(" ; ", parties) + ".";
    }

    private static string LigneResume(ReleveBudget releve)
    {
        return "Budget resume : service "
            + Mo(releve.MemoireServiceMo)
            + ", icone "
            + (releve.IconePresente ? Mo(releve.MemoireIconeMo) : "absente")
            + ", donnees "
            + Mo(releve.DisqueDonneesMo)
            + ", "
            + releve.MethodeMemoire
            + ".";
    }

    private static string Mo(double? valeur) =>
        (valeur ?? 0).ToString("0.###", CultureInfo.InvariantCulture) + " Mo";
}
