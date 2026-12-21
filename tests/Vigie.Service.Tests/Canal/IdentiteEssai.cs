using Vigie.Service.Canal;

namespace Vigie.Service.Tests.Canal;

internal sealed class IdentiteEssai : IVerificateurIdentite
{
    private int _lectures;

    public bool ProgrammeReconnu { get; init; } = true;

    public bool EstIcone { get; init; }

    public uint Session { get; init; } = 1;

    public uint? SessionApresPremiereLecture { get; init; }

    public IdentiteAppelant? Lire(nint handleCanal)
    {
        var lecture = Interlocked.Increment(ref _lectures);
        var session = Session;
        if (lecture > 1 && SessionApresPremiereLecture is { } suivante)
        {
            session = suivante;
        }

        return new IdentiteAppelant
        {
            Chemin = EstIcone ? @"C:\Vigie\Vigie.Tray.exe" : @"C:\Vigie\Vigie.App.exe",
            Session = session,
            Processus = (uint)Environment.ProcessId,
            ProgrammeReconnu = ProgrammeReconnu,
            EstIcone = EstIcone,
        };
    }
}

internal sealed class ElevationEssai : ISondeElevation
{
    public bool Eleve { get; init; }

    public bool JetonEleve(nint handleCanal) => Eleve;
}
