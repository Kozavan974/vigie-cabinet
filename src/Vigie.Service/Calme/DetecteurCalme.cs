namespace Vigie.Service.Calme;

/// <summary>
/// Moment calme : 15 min sans clavier ni souris, CPU &lt; 20 % sur la dernière
/// minute, pas de plein écran, secteur pour les tâches lourdes.
/// </summary>
public sealed class DetecteurCalme
{
    public static readonly TimeSpan InactiviteMinimale = TimeSpan.FromMinutes(15);
    public const double CpuCalmeMax = 20;
    public const double CpuInterruption = 50;

    private readonly IInactiviteSessions _inactivite;
    private readonly IOccupationProcesseur _processeur;
    private readonly IPleinEcran _pleinEcran;
    private readonly IAlimentationSecteur _alimentation;

    public DetecteurCalme(
        IInactiviteSessions inactivite,
        IOccupationProcesseur processeur,
        IPleinEcran pleinEcran,
        IAlimentationSecteur alimentation)
    {
        _inactivite = inactivite;
        _processeur = processeur;
        _pleinEcran = pleinEcran;
        _alimentation = alimentation;
    }

    public bool EstCalme(bool pourTacheLourde)
    {
        var mesure = _inactivite.Lire();
        if (mesure.SessionOuverte)
        {
            if (!mesure.IconesOntRepondu)
            {
                return false;
            }

            foreach (var secondes in mesure.InactifDepuisSecondes)
            {
                if (secondes < InactiviteMinimale.TotalSeconds)
                {
                    return false;
                }
            }

            if (_pleinEcran.EstActif() || mesure.PleinEcran)
            {
                return false;
            }
        }

        if (_processeur.PourcentDerniereMinute() >= CpuCalmeMax)
        {
            return false;
        }

        if (pourTacheLourde && _alimentation.SurBatterie())
        {
            return false;
        }

        return true;
    }

    public bool DoitInterrompre()
    {
        var mesure = _inactivite.Lire();
        if (mesure.SessionOuverte)
        {
            if (!mesure.IconesOntRepondu)
            {
                return true;
            }

            foreach (var secondes in mesure.InactifDepuisSecondes)
            {
                if (secondes < InactiviteMinimale.TotalSeconds)
                {
                    return true;
                }
            }

            if (_pleinEcran.EstActif() || mesure.PleinEcran)
            {
                return true;
            }
        }

        if (_processeur.PourcentCourant() > CpuInterruption)
        {
            return true;
        }

        return _alimentation.SurBatterie();
    }
}
