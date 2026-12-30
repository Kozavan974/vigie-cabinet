namespace Vigie.Service.Calme;

/// <summary>
/// Inactivité clavier/souris de chaque session ouverte, mesurée par l'icône.
/// </summary>
public interface IInactiviteSessions
{
    MesureInactivite Lire();
}

public sealed class MesureInactivite
{
    public MesureInactivite(
        bool sessionOuverte,
        bool iconesOntRepondu,
        IReadOnlyList<int> inactifDepuisSecondes,
        bool pleinEcran)
    {
        SessionOuverte = sessionOuverte;
        IconesOntRepondu = iconesOntRepondu;
        InactifDepuisSecondes = inactifDepuisSecondes;
        PleinEcran = pleinEcran;
    }

    public bool SessionOuverte { get; }

    public bool IconesOntRepondu { get; }

    public IReadOnlyList<int> InactifDepuisSecondes { get; }

    public bool PleinEcran { get; }

    public static MesureInactivite AucuneSession { get; } =
        new(sessionOuverte: false, iconesOntRepondu: true, [], pleinEcran: false);

    public static MesureInactivite SansReponse { get; } =
        new(sessionOuverte: true, iconesOntRepondu: false, [], pleinEcran: false);
}
