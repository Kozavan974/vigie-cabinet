namespace Vigie.Service.Installation;

public interface IGestionnaireServiceWindows
{
    void CreerEtConfigurer(string cheminExecutable);

    void Demarrer();

    void Arreter();

    void Supprimer();

    EtatServiceWindows LireEtat();
}
