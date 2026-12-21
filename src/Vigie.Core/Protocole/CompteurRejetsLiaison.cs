namespace Vigie.Core.Protocole;

/// <summary>
/// 10 rejets dans une fenêtre glissante de 60 s → fermer la connexion.
/// </summary>
public sealed class CompteurRejetsLiaison
{
    private readonly TimeProvider _horloge;
    private readonly Queue<DateTimeOffset> _rejets = new();

    public CompteurRejetsLiaison(TimeProvider? horloge = null)
    {
        _horloge = horloge ?? TimeProvider.System;
    }

    public int Compte => _rejets.Count;

    public bool NoterRejet()
    {
        var maintenant = _horloge.GetUtcNow();
        Purger(maintenant);
        _rejets.Enqueue(maintenant);
        return _rejets.Count >= LimitesProtocole.RejetsAvantFermeture;
    }

    private void Purger(DateTimeOffset maintenant)
    {
        while (_rejets.Count > 0 && maintenant - _rejets.Peek() > LimitesProtocole.FenetreRejets)
        {
            _rejets.Dequeue();
        }
    }
}
