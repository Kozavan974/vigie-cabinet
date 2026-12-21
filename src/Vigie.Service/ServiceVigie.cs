namespace Vigie.Service;

public sealed class ServiceVigie : BackgroundService
{
    private readonly CoordinateurService _coordinateur;

    public ServiceVigie(CoordinateurService coordinateur)
    {
        _coordinateur = coordinateur;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            _coordinateur.Demarrer();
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
            _coordinateur.MarquerArretPropre();
        }
    }
}
