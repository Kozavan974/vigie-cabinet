using Vigie.Service.Canal;

namespace Vigie.Service;

public sealed class ServiceVigie : BackgroundService
{
    private readonly CoordinateurService _coordinateur;
    private readonly TimeProvider _horloge;

    public ServiceVigie(CoordinateurService coordinateur, TimeProvider horloge)
    {
        _coordinateur = coordinateur;
        _horloge = horloge;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        ServeurCanal? canal = null;
        try
        {
            _coordinateur.Demarrer();
            canal = new ServeurCanal(
                new OptionsCanal(),
                () => _coordinateur.Magasin?.Etat,
                message => _coordinateur.Magasin?.Journal.Noter(message),
                _horloge,
                () => _coordinateur.Presence,
                () => _coordinateur.DernierReleveBudget);
            canal.Demarrer();
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
            _coordinateur.Magasin?.Journal.Noter("Boucle du service interrompue.");
        }
        finally
        {
            canal?.Dispose();
            _coordinateur.MarquerArretPropre();
        }
    }
}
