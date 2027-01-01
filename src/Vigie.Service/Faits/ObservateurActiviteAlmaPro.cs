using Vigie.Core.Faits;
using Vigie.Core.Stockage;

namespace Vigie.Service.Faits;

/// <summary>
/// Échantillonnage léger d’AlmaProV4.exe : une mesure par minute, jamais de boucle serrée.
/// </summary>
public sealed class ObservateurActiviteAlmaPro : IDisposable
{
    public static readonly TimeSpan Intervalle = TimeSpan.FromMinutes(1);

    private readonly MagasinJoursOuverture _magasin;
    private readonly TimeProvider _horloge;
    private readonly Func<string> _lireFuseau;
    private readonly Func<MagasinVigie?> _magasinVigie;
    private readonly object _verrou = new();
    private CancellationTokenSource? _annulation;
    private Task? _boucle;
    private DateTimeOffset? _dernierEchantillon;
    private bool _dispose;

    public ObservateurActiviteAlmaPro(
        MagasinJoursOuverture magasin,
        TimeProvider horloge,
        Func<string> lireFuseau,
        Func<MagasinVigie?> magasinVigie)
    {
        _magasin = magasin;
        _horloge = horloge;
        _lireFuseau = lireFuseau;
        _magasinVigie = magasinVigie;
    }

    public void Demarrer()
    {
        lock (_verrou)
        {
            if (_boucle is not null)
            {
                return;
            }

            _annulation = new CancellationTokenSource();
            _boucle = BouclerAsync(_annulation.Token);
        }
    }

    public void Dispose()
    {
        if (_dispose)
        {
            return;
        }

        _dispose = true;
        _annulation?.Cancel();
        try
        {
            _boucle?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (Exception)
        {
        }

        _annulation?.Dispose();
    }

    private async Task BouclerAsync(CancellationToken jeton)
    {
        Echantillonner();
        using var minuteur = new PeriodicTimer(Intervalle, _horloge);
        try
        {
            while (await minuteur.WaitForNextTickAsync(jeton).ConfigureAwait(false))
            {
                Echantillonner();
            }
        }
        catch (OperationCanceledException) when (jeton.IsCancellationRequested)
        {
        }
    }

    private void Echantillonner()
    {
        var maintenant = _horloge.GetUtcNow();
        var precedent = _dernierEchantillon ?? maintenant;
        _dernierEchantillon = maintenant;
        if (!ModuleSauvegardeAutonomeWindows.ProcessusPresent("AlmaProV4.exe"))
        {
            return;
        }

        var secondes = (int)Math.Clamp((maintenant - precedent).TotalSeconds, 0, 120);
        if (secondes <= 0)
        {
            secondes = (int)Intervalle.TotalSeconds;
        }

        var local = ConvertirCabinet(maintenant, _lireFuseau(), _horloge);
        _magasin.AjouterSecondes(DateOnly.FromDateTime(local.DateTime), secondes);
        try
        {
            _magasinVigie()?.ControlerBudget();
        }
        catch (Exception)
        {
        }
    }

    private static DateTimeOffset ConvertirCabinet(DateTimeOffset maintenant, string? id, TimeProvider horloge)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            try
            {
                return TimeZoneInfo.ConvertTime(maintenant, TimeZoneInfo.FindSystemTimeZoneById(id));
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.ConvertTime(maintenant, horloge.LocalTimeZone);
    }
}
