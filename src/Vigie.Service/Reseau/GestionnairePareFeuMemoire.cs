using Vigie.Core.Protocole;

namespace Vigie.Service.Reseau;

/// <summary>
/// Pare-feu simulé pour les tests.
/// </summary>
public sealed class GestionnairePareFeuMemoire : IGestionnairePareFeu
{
    private readonly List<string> _permanentes = [];
    private DateTimeOffset? _finAppairage;

    public IReadOnlyList<string> ReglesPermanentes => _permanentes;

    public DateTimeOffset? FinAppairage => _finAppairage;

    public bool RegleAppairagePresente => _finAppairage is not null;

    public bool AReglesPermanentes => _permanentes.Count > 0;

    public void AppliquerReglesPermanentes(IReadOnlyList<string> adressesTailscaleAppairees)
    {
        _permanentes.Clear();
        _permanentes.Add($"{LimitesProtocole.NomReglePareFeuTcp}:LocalSubnet");
        _permanentes.Add($"{LimitesProtocole.NomReglePareFeuUdp}:LocalSubnet");
        foreach (var adresse in adressesTailscaleAppairees)
        {
            _permanentes.Add($"tailscale:{adresse}");
        }
    }

    public void AppliquerRegleAppairageTailscale(DateTimeOffset fin)
    {
        _finAppairage = fin;
    }

    public void RetirerRegleAppairage()
    {
        _finAppairage = null;
    }

    public void RetirerReglesVigie()
    {
        _permanentes.Clear();
        _finAppairage = null;
    }
}
