using Vigie.Service.Canal;
using Vigie.Service.Reseau;

namespace Vigie.Service.Calme;

public sealed class PontSessionsCanal : IPontSessions
{
    private readonly ServeurCanal _canal;
    private readonly ILecteurSessionInteractive _sessions;

    public PontSessionsCanal(ServeurCanal canal, ILecteurSessionInteractive sessions)
    {
        _canal = canal;
        _sessions = sessions;
    }

    public MesureInactivite Lire()
    {
        var (ouverte, _) = _sessions.Lire();
        return _canal.LireInactiviteSessions(ouverte);
    }
}
