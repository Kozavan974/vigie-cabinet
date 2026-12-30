namespace Vigie.Service.Calme;

public interface IAlimentationSecteur
{
    /// <summary>
    /// Vrai seulement si Windows indique explicitement la batterie
    /// (<c>ACLineStatus == 0</c>). Un état inconnu ne bloque pas.
    /// </summary>
    bool SurBatterie();
}
