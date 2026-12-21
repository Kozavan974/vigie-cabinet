using System.ServiceProcess;

namespace Vigie.Service;

/// <summary>
/// Interprète les notifications d’alimentation. Prêt pour la présence du jalon suivant.
/// </summary>
public sealed class ObservateurAlimentation
{
    private readonly ILecteurDemarrage _lecteur;
    private readonly List<EvenementCycle> _evenements = [];
    private readonly object _verrou = new();

    public ObservateurAlimentation(ILecteurDemarrage lecteur)
    {
        _lecteur = lecteur;
    }

    public bool EnVeille { get; private set; }

    public TypeDemarrage DernierTypeDemarrage { get; private set; } = TypeDemarrage.Inconnu;

    public IReadOnlyList<EvenementCycle> Evenements
    {
        get
        {
            lock (_verrou)
            {
                return _evenements.ToArray();
            }
        }
    }

    public bool TraiterDiffusion(PowerBroadcastStatus statut)
    {
        switch (statut)
        {
            case PowerBroadcastStatus.QuerySuspend:
                Ajouter(EvenementCycle.VeilleDemandee);
                return true;

            case PowerBroadcastStatus.Suspend:
                EnVeille = true;
                Ajouter(EvenementCycle.Veille);
                return true;

            case PowerBroadcastStatus.ResumeSuspend:
            case PowerBroadcastStatus.ResumeAutomatic:
            case PowerBroadcastStatus.ResumeCritical:
                TraiterReprise();
                return true;

            default:
                return true;
        }
    }

    public void SignalerArret()
    {
        EnVeille = false;
        Ajouter(EvenementCycle.Arret);
    }

    public void SignalerDemarrage(TypeDemarrage type)
    {
        DernierTypeDemarrage = type;
        Ajouter(EvenementCycle.Demarrage);
    }

    private void TraiterReprise()
    {
        EnVeille = false;
        TypeDemarrage type;
        try
        {
            type = _lecteur.Lire();
        }
        catch (Exception)
        {
            type = TypeDemarrage.Inconnu;
        }

        DernierTypeDemarrage = type;
        if (type == TypeDemarrage.Rapide)
        {
            Ajouter(EvenementCycle.Arret);
            Ajouter(EvenementCycle.Demarrage);
            return;
        }

        Ajouter(EvenementCycle.Reprise);
    }

    private void Ajouter(EvenementCycle evenement)
    {
        lock (_verrou)
        {
            _evenements.Add(evenement);
        }
    }
}
