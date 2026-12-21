namespace Vigie.Service.Installation;

public interface IGestionnaireAcl
{
    void AppliquerProgramme(string dossier);

    void AppliquerDonnees(string dossier);

    void AppliquerSecrets(string dossier);

    void AppliquerMisDeCote(string dossier);

    bool ProgrammeConforme(string dossier);

    bool DonneesConformes(string dossier);

    bool SecretsConformes(string dossier);
}
