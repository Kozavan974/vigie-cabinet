using Vigie.Core.Almapro;

namespace Vigie.Core.Faits;

/// <summary>
/// Accès et liste des sauvegardes via le lecteur AlmaPro (métadonnées seules).
/// </summary>
public sealed class MetadonneesSauvegardeLecteur : IMetadonneesSauvegarde
{
    private readonly LecteurFichiersAlmaPro _lecteur;

    public MetadonneesSauvegardeLecteur(LecteurFichiersAlmaPro? lecteur = null)
    {
        _lecteur = lecteur ?? new LecteurFichiersAlmaPro();
    }

    public AccesDossier Acces(string dossier)
    {
        if (string.IsNullOrWhiteSpace(dossier))
        {
            return AccesDossier.Illisible;
        }

        try
        {
            if (!Directory.Exists(dossier))
            {
                var racine = Path.GetPathRoot(dossier);
                if (!string.IsNullOrEmpty(racine) && racine.Length >= 2 && racine[1] == ':'
                    && !Directory.Exists(racine))
                {
                    return AccesDossier.Absent;
                }

                return AccesDossier.Absent;
            }

            _ = Directory.EnumerateFileSystemEntries(dossier).Any();
            return AccesDossier.Accessible;
        }
        catch (UnauthorizedAccessException)
        {
            return AccesDossier.AccesRefuse;
        }
        catch (DirectoryNotFoundException)
        {
            return AccesDossier.Absent;
        }
        catch (IOException)
        {
            return AccesDossier.Illisible;
        }
        catch (Exception)
        {
            return AccesDossier.Illisible;
        }
    }

    public IReadOnlyList<MetadonneeFichierFaits> Lister(string dossier)
    {
        var lecture = _lecteur.ListerMetadonneesSauvegarde(dossier);
        if (!lecture.EstLu || lecture.Valeur is null)
        {
            return [];
        }

        var liste = new List<MetadonneeFichierFaits>(lecture.Valeur.Fichiers.Count);
        foreach (var f in lecture.Valeur.Fichiers)
        {
            liste.Add(new MetadonneeFichierFaits
            {
                Nom = f.Nom,
                Chemin = f.Chemin,
                DateModification = f.DateModification,
                Taille = f.Taille,
            });
        }

        return liste;
    }
}
