using Vigie.Texts;

namespace Vigie.Service.Installation;

/// <summary>
/// Fichiers mis de côté : remettre, garder (défaut) avec note d’origine, ou supprimer.
/// </summary>
public sealed class GestionnaireFichiersMisDeCoteWindows : IGestionnaireFichiersMisDeCote
{
    private readonly string _source;
    private readonly string _destination;
    private readonly IGestionnaireAcl _acl;

    public GestionnaireFichiersMisDeCoteWindows(
        string dossierSource,
        string dossierDestination,
        IGestionnaireAcl acl)
    {
        _source = dossierSource;
        _destination = dossierDestination;
        _acl = acl;
    }

    public bool ADesFichiers() =>
        Directory.Exists(_source) && Directory.EnumerateFileSystemEntries(_source).Any();

    public void Appliquer(ChoixFichiersMisDeCote choix)
    {
        if (!ADesFichiers())
        {
            return;
        }

        switch (choix)
        {
            case ChoixFichiersMisDeCote.Remettre:
                Remettre();
                break;
            case ChoixFichiersMisDeCote.Supprimer:
                Directory.Delete(_source, recursive: true);
                break;
            default:
                Garder();
                break;
        }
    }

    private void Garder()
    {
        Directory.CreateDirectory(_destination);
        _acl.AppliquerMisDeCote(_destination);
        foreach (var fichier in Directory.GetFiles(_source))
        {
            var nom = Path.GetFileName(fichier);
            File.Copy(fichier, Path.Combine(_destination, nom), overwrite: true);
        }

        File.WriteAllText(
            Path.Combine(_destination, "LISEZMOI.txt"),
            Textes.Lire("desinstall.fichiers_origine"));
    }

    private void Remettre()
    {
        // Remise en place : les fichiers restent disponibles pour l’utilisateur / la maintenance.
        Garder();
    }
}
