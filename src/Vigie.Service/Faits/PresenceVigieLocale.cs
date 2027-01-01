using Vigie.Core.Faits;
using Vigie.Service.Reseau;

namespace Vigie.Service.Faits;

public sealed class PresenceVigieLocale : ISondePresenceVigie
{
    private readonly Func<ISourcePresenceLocale?> _lire;

    public PresenceVigieLocale(Func<ISourcePresenceLocale?> lire)
    {
        _lire = lire;
    }

    public bool ServeurJoignable => _lire()?.ServeurJoignable ?? false;
}
