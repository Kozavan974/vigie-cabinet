using Vigie.Core.Canal;

namespace Vigie.Service.Canal;

/// <summary>
/// 10 rejets en 1 minute : fermeture, puis refus du même processus pendant 1 minute.
/// </summary>
public sealed class CompteurRejets
{
    private readonly TimeProvider _horloge;
    private readonly object _verrou = new();
    private readonly Dictionary<uint, EtatProcessus> _etats = [];

    public CompteurRejets(TimeProvider horloge)
    {
        _horloge = horloge;
    }

    public bool EstRefuse(uint processus)
    {
        lock (_verrou)
        {
            if (!_etats.TryGetValue(processus, out var etat))
            {
                return false;
            }

            var maintenant = _horloge.GetUtcNow();
            if (etat.RefuseJusqua is { } jusqua && maintenant < jusqua)
            {
                return true;
            }

            if (etat.RefuseJusqua is { } expire && maintenant >= expire)
            {
                _etats.Remove(processus);
            }

            return false;
        }
    }

    /// <summary>
    /// Enregistre un rejet. Retourne vrai si la connexion doit être fermée.
    /// </summary>
    public bool NoterRejet(uint processus)
    {
        lock (_verrou)
        {
            var maintenant = _horloge.GetUtcNow();
            if (!_etats.TryGetValue(processus, out var etat) || maintenant - etat.DebutFenetre > LimitesCanal.FenetreRejets)
            {
                etat = new EtatProcessus { DebutFenetre = maintenant, Nombre = 0 };
                _etats[processus] = etat;
            }

            etat.Nombre++;
            if (etat.Nombre < LimitesCanal.RejetsAvantFermeture)
            {
                return false;
            }

            etat.RefuseJusqua = maintenant + LimitesCanal.DureeRefus;
            return true;
        }
    }

    private sealed class EtatProcessus
    {
        public DateTimeOffset DebutFenetre { get; set; }

        public int Nombre { get; set; }

        public DateTimeOffset? RefuseJusqua { get; set; }
    }
}
