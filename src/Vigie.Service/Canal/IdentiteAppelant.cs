namespace Vigie.Service.Canal;

public sealed class IdentiteAppelant
{
    public required string Chemin { get; init; }

    public required uint Session { get; init; }

    public required uint Processus { get; init; }

    public required bool ProgrammeReconnu { get; init; }

    public required bool EstIcone { get; init; }
}

public interface IVerificateurIdentite
{
    IdentiteAppelant? Lire(nint handleCanal);
}

public interface ISondeElevation
{
    bool JetonEleve(nint handleCanal);
}
