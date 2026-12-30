namespace Vigie.Service.Calme;

public interface IOccupationProcesseur
{
    /// <summary>Occupation moyenne, 0 à 100, sur la dernière minute si connue.</summary>
    double PourcentDerniereMinute();

    /// <summary>Occupation instantanée ou du dernier échantillon, 0 à 100.</summary>
    double PourcentCourant();
}
