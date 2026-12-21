namespace Vigie.Core;

public sealed class ExecuteurControles
{
    private readonly Func<Cout, TimeSpan> _delais;
    private readonly TimeProvider _horloge;

    public ExecuteurControles(Func<Cout, TimeSpan>? delais = null, TimeProvider? horloge = null)
    {
        _delais = delais ?? DelaisControle.Pour;
        _horloge = horloge ?? TimeProvider.System;
    }

    public async Task<ResultatControle> ExecuterAsync(IControle controle, CancellationToken jeton = default)
    {
        ArgumentNullException.ThrowIfNull(controle);

        var delai = _delais(controle.Cout);
        using var delaiCts = new CancellationTokenSource(delai, _horloge);
        using var lie = CancellationTokenSource.CreateLinkedTokenSource(jeton, delaiCts.Token);

        Task<ResultatControle> tache;
        try
        {
            tache = controle.ExecuterAsync(lie.Token);
        }
        catch (Exception)
        {
            return NonVerifie(controle);
        }

        try
        {
            return await tache.WaitAsync(delai, _horloge, jeton).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            await AnnulerEtAttendreAsync(lie, tache).ConfigureAwait(false);
            return NonVerifie(controle);
        }
        catch (OperationCanceledException) when (jeton.IsCancellationRequested)
        {
            await AnnulerEtAttendreAsync(lie, tache).ConfigureAwait(false);
            throw;
        }
        catch (OperationCanceledException)
        {
            await AnnulerEtAttendreAsync(lie, tache).ConfigureAwait(false);
            return NonVerifie(controle);
        }
        catch (Exception)
        {
            Observer(tache);
            return NonVerifie(controle);
        }
    }

    public async Task<IReadOnlyList<ResultatControle>> ExecuterLotAsync(
        IReadOnlyList<IControle> controles,
        CancellationToken jeton = default)
    {
        ArgumentNullException.ThrowIfNull(controles);

        var resultats = new List<ResultatControle>(controles.Count);
        foreach (var controle in controles)
        {
            jeton.ThrowIfCancellationRequested();
            resultats.Add(await ExecuterAsync(controle, jeton).ConfigureAwait(false));
        }

        return resultats;
    }

    private ResultatControle NonVerifie(IControle controle) =>
        ResultatControle.NonVerifie(controle.Code, controle.Contexte, _horloge.GetLocalNow());

    private async Task AnnulerEtAttendreAsync(CancellationTokenSource source, Task tache)
    {
        try
        {
            await source.CancelAsync().ConfigureAwait(false);
        }
        catch (ObjectDisposedException)
        {
        }

        try
        {
            await tache.WaitAsync(TimeSpan.FromSeconds(1), _horloge).ConfigureAwait(false);
        }
        catch (Exception)
        {
            Observer(tache);
        }
    }

    private static void Observer(Task tache)
    {
        _ = tache.ContinueWith(
            static terminee => _ = terminee.Exception,
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }
}
