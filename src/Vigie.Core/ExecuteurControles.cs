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

    public Task<ResultatControle> ExecuterAsync(IControle controle, CancellationToken jeton = default) =>
        ExecuterAsync(controle, ContexteExecution.Defaut, jeton, CancellationToken.None);

    public async Task<ResultatControle> ExecuterAsync(
        IControle controle,
        ContexteExecution contexte,
        CancellationToken jetonArret,
        CancellationToken jetonMomentCalme = default)
    {
        ArgumentNullException.ThrowIfNull(controle);
        ArgumentNullException.ThrowIfNull(contexte);

        jetonArret.ThrowIfCancellationRequested();
        if (jetonMomentCalme.IsCancellationRequested)
        {
            throw new PerteMomentCalmeException(jetonMomentCalme);
        }

        if (!RoleApplicable(controle.Roles, contexte.Role))
        {
            return ResultatControle.SansObjet(controle.Code, controle.Contexte, Maintenant());
        }

        if (controle.Contexte == Contexte.Session && contexte.LanceADistance)
        {
            return ResultatControle.CreerAVerifierSurLePoste(controle.Code, controle.Contexte, Maintenant());
        }

        if (controle.Contexte == Contexte.Session && !contexte.SessionOuverte)
        {
            return NonVerifie(controle);
        }

        var delai = _delais(controle.Cout);
        using var delaiCts = new CancellationTokenSource(delai, _horloge);
        using var lie = CancellationTokenSource.CreateLinkedTokenSource(
            jetonArret,
            jetonMomentCalme,
            delaiCts.Token);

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
            var brut = await tache.WaitAsync(delai, _horloge, lie.Token).ConfigureAwait(false);
            return Normaliser(controle, brut);
        }
        catch (TimeoutException)
        {
            await AnnulerEtAttendreAsync(lie, tache).ConfigureAwait(false);
            return NonVerifie(controle);
        }
        catch (OperationCanceledException) when (jetonArret.IsCancellationRequested)
        {
            await AnnulerEtAttendreAsync(lie, tache).ConfigureAwait(false);
            throw;
        }
        catch (OperationCanceledException) when (jetonMomentCalme.IsCancellationRequested)
        {
            await AnnulerEtAttendreAsync(lie, tache).ConfigureAwait(false);
            throw new PerteMomentCalmeException(jetonMomentCalme);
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

    public Task<IReadOnlyList<ResultatControle>> ExecuterLotAsync(
        IReadOnlyList<IControle> controles,
        CancellationToken jeton = default) =>
        ExecuterLotAsync(controles, ContexteExecution.Defaut, jeton, CancellationToken.None);

    public async Task<IReadOnlyList<ResultatControle>> ExecuterLotAsync(
        IReadOnlyList<IControle> controles,
        ContexteExecution contexte,
        CancellationToken jetonArret,
        CancellationToken jetonMomentCalme = default)
    {
        ArgumentNullException.ThrowIfNull(controles);
        ArgumentNullException.ThrowIfNull(contexte);

        var resultats = new List<ResultatControle>(controles.Count);
        foreach (var controle in controles)
        {
            jetonArret.ThrowIfCancellationRequested();
            if (jetonMomentCalme.IsCancellationRequested)
            {
                throw new PerteMomentCalmeException(jetonMomentCalme);
            }

            resultats.Add(await ExecuterAsync(controle, contexte, jetonArret, jetonMomentCalme).ConfigureAwait(false));
        }

        return resultats;
    }

    public static bool RoleApplicable(RolePoste rolesControle, RolePoste rolePoste)
    {
        if (rolePoste == RolePoste.Tous || rolePoste == RolePoste.Aucun)
        {
            return rolePoste == RolePoste.Tous;
        }

        return (rolesControle & rolePoste) != 0;
    }

    private ResultatControle Normaliser(IControle controle, ResultatControle brut)
    {
        var niveau = brut.Niveau;
        var details = FiltreDetails.Filtrer(brut.Details);
        return new ResultatControle(
            controle.Code,
            niveau,
            brut.MesureLe == default ? Maintenant() : brut.MesureLe,
            controle.Contexte,
            aVerifierSurLePoste: niveau == Niveau.AVerifierSurLePoste,
            details,
            brut.NomPoste);
    }

    private ResultatControle NonVerifie(IControle controle) =>
        ResultatControle.NonVerifie(controle.Code, controle.Contexte, Maintenant());

    private DateTimeOffset Maintenant() => _horloge.GetUtcNow();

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
