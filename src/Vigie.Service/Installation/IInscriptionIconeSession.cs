namespace Vigie.Service.Installation;

public interface IInscriptionIconeSession
{
    void Inscrire(string cheminTray);

    void Retirer();

    bool EstInscrite();
}
