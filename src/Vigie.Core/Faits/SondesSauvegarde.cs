namespace Vigie.Core.Faits;

public enum AccesDossier
{
    Absent,
    Accessible,
    AccesRefuse,
    Illisible,
}

public sealed class MetadonneeFichierFaits
{
    public required string Nom { get; init; }

    public required string Chemin { get; init; }

    public DateTime DateModification { get; init; }

    public long Taille { get; init; }
}

public interface IMetadonneesSauvegarde
{
    AccesDossier Acces(string dossier);

    IReadOnlyList<MetadonneeFichierFaits> Lister(string dossier);
}

public interface IActiviteAlmaPro
{
    DateOnly? DebutHistorique { get; }

    int JoursOuvertureObserves { get; }

    int CompterJoursOuverture(DateOnly depuisExclu, DateOnly jusquInclus);
}

public interface IEspaceVolume
{
    long? LibreOctets(string chemin);
}

public interface IDisquePhysique
{
    IReadOnlyList<int>? Numeros(string chemin);
}

public interface IRacinesSynchronisation
{
    string? ServicePour(string chemin);
}

public interface IModuleSauvegardeAutonome
{
    bool ProgrammePresent { get; }

    bool ProcessusEnCours { get; }

    bool InscritDemarrage { get; }

    bool SessionInteractiveOuverte { get; }
}

public interface ISourceFaitsSauvegarde
{
    FaitsSauvegarde Lire();
}
