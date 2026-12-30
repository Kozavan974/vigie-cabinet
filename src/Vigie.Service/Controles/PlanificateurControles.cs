using Vigie.Checks;
using Vigie.Core;
using Vigie.Core.Stockage;
using Vigie.Service.Calme;

namespace Vigie.Service.Controles;

/// <summary>
/// Contrôles légers toutes les 15 minutes ; lourds au plus toutes les 6 heures
/// au moment calme, après 2 minutes. Reprise d'une passe lourde interrompue.
/// </summary>
public sealed class PlanificateurControles : IDisposable
{
    public static readonly TimeSpan IntervalleLegers = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan IntervalleLourds = TimeSpan.FromHours(6);
    public static readonly TimeSpan PauseApresInterruption = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan PasSurveillance = TimeSpan.FromSeconds(15);

    private readonly MagasinVigie _magasin;
    private readonly ExecuteurControles _executeur;
    private readonly DetecteurCalme _calme;
    private readonly TimeProvider _horloge;
    private readonly TimeSpan _delaiDemarrage;
    private readonly TimeSpan _intervalleLegers;
    private readonly TimeSpan _intervalleLourds;
    private readonly TimeSpan _pauseApresInterruption;
    private readonly IReadOnlyList<IControle> _controles;
    private readonly Func<bool> _travailLourdAutorise;
    private readonly Func<ContexteExecution> _lireContexte;
    private readonly SemaphoreSlim _execution = new(1, 1);
    private readonly object _verrou = new();
    private readonly List<string> _lourdsFaits = [];
    private CancellationTokenSource? _annulation;
    private CancellationTokenSource? _momentCalme;
    private Task? _boucle;
    private DateTimeOffset? _interrompuLe;
    private bool _dispose;

    public PlanificateurControles(
        MagasinVigie magasin,
        DetecteurCalme calme,
        TimeProvider horloge,
        TimeSpan delaiDemarrage,
        Func<bool> travailLourdAutorise,
        Func<ContexteExecution> lireContexte,
        IReadOnlyList<IControle>? controles = null,
        ExecuteurControles? executeur = null,
        TimeSpan? intervalleLegers = null,
        TimeSpan? intervalleLourds = null,
        TimeSpan? pauseApresInterruption = null)
    {
        _magasin = magasin;
        _calme = calme;
        _horloge = horloge;
        _delaiDemarrage = delaiDemarrage < TimeSpan.Zero ? TimeSpan.Zero : delaiDemarrage;
        _travailLourdAutorise = travailLourdAutorise;
        _lireContexte = lireContexte;
        _controles = controles ?? CatalogueControles.Tous;
        _executeur = executeur ?? new ExecuteurControles(horloge: horloge);
        _intervalleLegers = intervalleLegers ?? IntervalleLegers;
        _intervalleLourds = intervalleLourds ?? IntervalleLourds;
        _pauseApresInterruption = pauseApresInterruption ?? PauseApresInterruption;
    }

    public IReadOnlyList<string> LourdsFaits
    {
        get
        {
            lock (_verrou)
            {
                return _lourdsFaits.ToArray();
            }
        }
    }

    public void Demarrer()
    {
        ObjectDisposedException.ThrowIf(_dispose, this);
        if (_boucle is not null)
        {
            return;
        }

        _annulation = new CancellationTokenSource();
        _boucle = BouclerAsync(_annulation.Token);
    }

    public Task LancerMaintenant(Cout cout, CancellationToken jeton = default) =>
        ExecuterPasseAsync(cout, jeton, force: true);

    public Task DeclencherEvenement(CancellationToken jeton = default) =>
        ExecuterPasseAsync(Cout.Leger, jeton, force: true);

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
            _momentCalme?.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        try
        {
            _boucle?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (Exception)
        {
        }

        _annulation?.Dispose();
        _momentCalme?.Dispose();
        _execution.Dispose();
    }

    private async Task BouclerAsync(CancellationToken jeton)
    {
        try
        {
            if (_delaiDemarrage > TimeSpan.Zero)
            {
                await Task.Delay(_delaiDemarrage, _horloge, jeton).ConfigureAwait(false);
            }

            await RattraperAsync(jeton).ConfigureAwait(false);

            while (!jeton.IsCancellationRequested)
            {
                await SurveillerInterruptionAsync(jeton).ConfigureAwait(false);
                await ExecuterPasseAsync(Cout.Leger, jeton, force: false).ConfigureAwait(false);
                await ExecuterPasseAsync(Cout.Lourd, jeton, force: false).ConfigureAwait(false);
                await Task.Delay(PasSurveillance, _horloge, jeton).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (jeton.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
            _magasin.Journal.Noter("Planificateur de controles interrompu.");
        }
    }

    private async Task RattraperAsync(CancellationToken jeton)
    {
        await ExecuterPasseAsync(Cout.Leger, jeton, force: false).ConfigureAwait(false);
        await ExecuterPasseAsync(Cout.Lourd, jeton, force: false).ConfigureAwait(false);
    }

    private async Task SurveillerInterruptionAsync(CancellationToken jeton)
    {
        if (_momentCalme is null)
        {
            return;
        }

        if (_calme.DoitInterrompre())
        {
            try
            {
                await _momentCalme.CancelAsync().ConfigureAwait(false);
            }
            catch (ObjectDisposedException)
            {
            }
        }

        jeton.ThrowIfCancellationRequested();
    }

    private async Task ExecuterPasseAsync(Cout cout, CancellationToken jeton, bool force)
    {
        if (!force && !EstEchue(cout))
        {
            return;
        }

        if (cout == Cout.Lourd)
        {
            if (!_travailLourdAutorise())
            {
                return;
            }

            if (!PauseEcoulee())
            {
                return;
            }

            if (!_calme.EstCalme(pourTacheLourde: true))
            {
                return;
            }
        }

        await _execution.WaitAsync(jeton).ConfigureAwait(false);
        try
        {
            if (cout == Cout.Lourd)
            {
                await ExecuterLourdsAsync(jeton).ConfigureAwait(false);
            }
            else
            {
                await ExecuterLegersAsync(jeton).ConfigureAwait(false);
            }
        }
        finally
        {
            _execution.Release();
        }
    }

    private async Task ExecuterLegersAsync(CancellationToken jeton)
    {
        var lot = _controles.Where(c => c.Cout == Cout.Leger).ToList();
        var resultats = await _executeur.ExecuterLotAsync(lot, _lireContexte(), jeton).ConfigureAwait(false);
        Enregistrer(resultats);
        MarquerReussite(Cout.Leger);
    }

    private async Task ExecuterLourdsAsync(CancellationToken jeton)
    {
        _momentCalme?.Dispose();
        _momentCalme = new CancellationTokenSource();
        var jetonCalme = _momentCalme.Token;
        var restants = ControlesLourdsRestants();
        using var surveillance = CancellationTokenSource.CreateLinkedTokenSource(jeton);
        var tacheSurveillance = SurveillerCalmePendantPasseAsync(surveillance.Token);
        try
        {
            foreach (var controle in restants)
            {
                jeton.ThrowIfCancellationRequested();
                if (_calme.DoitInterrompre())
                {
                    throw new PerteMomentCalmeException(jetonCalme);
                }

                var resultat = await _executeur.ExecuterAsync(
                    controle,
                    _lireContexte(),
                    jeton,
                    jetonCalme).ConfigureAwait(false);
                Enregistrer([resultat]);
                lock (_verrou)
                {
                    if (!_lourdsFaits.Contains(controle.Code, StringComparer.Ordinal))
                    {
                        _lourdsFaits.Add(controle.Code);
                    }
                }
            }

            lock (_verrou)
            {
                _lourdsFaits.Clear();
            }

            _interrompuLe = null;
            MarquerReussite(Cout.Lourd);
        }
        catch (PerteMomentCalmeException)
        {
            _interrompuLe = _horloge.GetUtcNow();
            _magasin.Journal.Noter("Passe lourde interrompue : moment calme perdu.");
        }
        catch (OperationCanceledException) when (jeton.IsCancellationRequested)
        {
            throw;
        }
        finally
        {
            try
            {
                await surveillance.CancelAsync().ConfigureAwait(false);
            }
            catch (ObjectDisposedException)
            {
            }

            try
            {
                await tacheSurveillance.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    private async Task SurveillerCalmePendantPasseAsync(CancellationToken jeton)
    {
        try
        {
            while (!jeton.IsCancellationRequested)
            {
                await Task.Delay(PasSurveillance, _horloge, jeton).ConfigureAwait(false);
                if (_calme.DoitInterrompre())
                {
                    try
                    {
                        _momentCalme?.Cancel();
                    }
                    catch (ObjectDisposedException)
                    {
                    }

                    return;
                }
            }
        }
        catch (OperationCanceledException) when (jeton.IsCancellationRequested)
        {
        }
    }

    private List<IControle> ControlesLourdsRestants()
    {
        HashSet<string> faits;
        lock (_verrou)
        {
            faits = new HashSet<string>(_lourdsFaits, StringComparer.Ordinal);
        }

        return _controles.Where(c => c.Cout == Cout.Lourd && !faits.Contains(c.Code)).ToList();
    }

    private void Enregistrer(IReadOnlyList<ResultatControle> resultats)
    {
        if (resultats.Count == 0)
        {
            return;
        }

        var nom = NomPoste();
        var stockes = resultats.Select(r => ResultatStocke.Depuis(r, nom)).ToList();
        _magasin.EnregistrerResultats(stockes);
    }

    private void MarquerReussite(Cout cout)
    {
        var maintenant = FuseauMaintenant();
        _magasin.MettreAJourEtat(etat =>
        {
            if (cout == Cout.Leger)
            {
                etat.Taches.ControlesLegers.DerniereReussite = maintenant;
            }
            else
            {
                etat.Taches.ControlesLourds.DerniereReussite = maintenant;
            }
        });
    }

    private bool EstEchue(Cout cout)
    {
        var derniere = cout == Cout.Leger
            ? _magasin.Etat.Taches.ControlesLegers.DerniereReussite
            : _magasin.Etat.Taches.ControlesLourds.DerniereReussite;
        if (derniere is null)
        {
            return true;
        }

        var intervalle = cout == Cout.Leger ? _intervalleLegers : _intervalleLourds;
        return _horloge.GetUtcNow() - derniere.Value.ToUniversalTime() >= intervalle;
    }

    private bool PauseEcoulee()
    {
        if (_interrompuLe is null)
        {
            return true;
        }

        return _horloge.GetUtcNow() - _interrompuLe.Value >= _pauseApresInterruption;
    }

    private string NomPoste()
    {
        var nom = _magasin.Etat.NomPoste;
        return string.IsNullOrWhiteSpace(nom) ? Environment.MachineName : nom;
    }

    private DateTimeOffset FuseauMaintenant()
    {
        var id = _magasin.Etat.Cabinet.Fuseau;
        if (!string.IsNullOrWhiteSpace(id))
        {
            try
            {
                return TimeZoneInfo.ConvertTime(
                    _horloge.GetUtcNow(),
                    TimeZoneInfo.FindSystemTimeZoneById(id));
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.ConvertTime(_horloge.GetUtcNow(), _horloge.LocalTimeZone);
    }
}
