namespace Vigie.Service.Reseau;

/// <summary>
/// Abstraction du pare-feu Windows (INetFwPolicy2) pour tests.
/// </summary>
public interface IGestionnairePareFeu
{
    void AppliquerReglesPermanentes(IReadOnlyList<string> adressesTailscaleAppairees);

    void AppliquerRegleAppairageTailscale(DateTimeOffset fin);

    void RetirerRegleAppairage();

    void RetirerReglesVigie();

    bool RegleAppairagePresente { get; }

    bool AReglesPermanentes { get; }
}
