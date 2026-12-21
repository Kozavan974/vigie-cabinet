namespace Vigie.Service.Installation;

public interface IGestionnaireFichiersMisDeCote
{
    bool ADesFichiers();

    void Appliquer(ChoixFichiersMisDeCote choix);
}
