namespace Vigie.Core.Budget;

/// <summary>
/// Mesures brutes d’un processus Vigie. Immuable, sans accès Windows.
/// </summary>
public sealed class FaitsProcessusBudget
{
    public FaitsProcessusBudget(
        int pid,
        long workingSetOctets,
        long memoirePriveeOctets,
        long? memoirePriveeResidenteOctets,
        TimeSpan tempsProcesseur,
        string methodeMemoire,
        bool lectureReussie,
        bool accesRefuse = false)
    {
        Pid = pid;
        WorkingSetOctets = workingSetOctets;
        MemoirePriveeOctets = memoirePriveeOctets;
        MemoirePriveeResidenteOctets = memoirePriveeResidenteOctets;
        TempsProcesseur = tempsProcesseur;
        MethodeMemoire = methodeMemoire;
        LectureReussie = lectureReussie;
        AccesRefuse = accesRefuse;
    }

    public int Pid { get; }

    public long WorkingSetOctets { get; }

    public long MemoirePriveeOctets { get; }

    public long? MemoirePriveeResidenteOctets { get; }

    public TimeSpan TempsProcesseur { get; }

    public string MethodeMemoire { get; }

    public bool LectureReussie { get; }

    public bool AccesRefuse { get; }

    public long MemoireBudgetOctets =>
        string.Equals(MethodeMemoire, MethodeMemoireBudget.PrivateWorkingSet, StringComparison.Ordinal)
        && MemoirePriveeResidenteOctets is long residente
            ? residente
            : MemoirePriveeOctets;
}
