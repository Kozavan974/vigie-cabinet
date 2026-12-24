namespace Vigie.Service.Installation;

public interface IGestionnaireAcl
{
    void AppliquerProgramme(string dossier);

    void AppliquerDonnees(string dossier);

    void AppliquerSecrets(string dossier);

    /// <summary>
    /// Rouvre temporairement secrets pour un administrateur, y compris si le
    /// propriétaire est LocalSystem.
    /// </summary>
    void RouvrirSecrets(string dossier);

    void AppliquerMisDeCote(string dossier);

    bool ProgrammeConforme(string dossier);

    bool DonneesConformes(string dossier);

    bool SecretsConformes(string dossier);
}
