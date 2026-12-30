namespace Vigie.Service.Calme;

public sealed class InactiviteDepuisPont : IInactiviteSessions
{
    private readonly IPontSessions _pont;

    public InactiviteDepuisPont(IPontSessions pont) => _pont = pont;

    public MesureInactivite Lire() => _pont.Lire();
}

public sealed class PleinEcranDepuisPont : IPleinEcran
{
    private readonly IPontSessions _pont;

    public PleinEcranDepuisPont(IPontSessions pont) => _pont = pont;

    public bool EstActif()
    {
        var mesure = _pont.Lire();
        return mesure.SessionOuverte && (!mesure.IconesOntRepondu || mesure.PleinEcran);
    }
}

/// <summary>
/// Tant que le canal n'est pas branché : aucune session vue, le poste peut être calme
/// si le processeur l'est. Dès qu'une session est signalée sans icône, non calme.
/// </summary>
public sealed class PontSessionsAbsent : IPontSessions
{
    private readonly Func<bool> _sessionOuverte;

    public PontSessionsAbsent(Func<bool>? sessionOuverte = null)
    {
        _sessionOuverte = sessionOuverte ?? (() => false);
    }

    public MesureInactivite Lire() =>
        _sessionOuverte() ? MesureInactivite.SansReponse : MesureInactivite.AucuneSession;
}
