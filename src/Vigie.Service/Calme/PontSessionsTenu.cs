using Vigie.Service.Reseau;

namespace Vigie.Service.Calme;

/// <summary>
/// Pont branché après le démarrage du canal. Tant qu'il est vide, une session
/// ouverte est considérée sans réponse d'icône.
/// </summary>
public sealed class PontSessionsTenu : IPontSessions
{
    private readonly ILecteurSessionInteractive _sessions;
    private IPontSessions? _interne;

    public PontSessionsTenu(ILecteurSessionInteractive sessions)
    {
        _sessions = sessions;
    }

    public void Brancher(IPontSessions pont) => _interne = pont;

    public MesureInactivite Lire()
    {
        if (_interne is not null)
        {
            return _interne.Lire();
        }

        var (ouverte, _) = _sessions.Lire();
        return ouverte ? MesureInactivite.SansReponse : MesureInactivite.AucuneSession;
    }
}
