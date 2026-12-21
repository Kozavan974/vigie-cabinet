namespace Vigie.Core.Stockage;

public sealed class ResultatBudget
{
    public ResultatBudget(
        long tailleOctets,
        bool seuilAtteint,
        bool informationPlafond,
        IReadOnlyList<string> effacements)
    {
        TailleOctets = tailleOctets;
        SeuilAtteint = seuilAtteint;
        InformationPlafond = informationPlafond;
        Effacements = effacements;
    }

    public long TailleOctets { get; }

    public bool SeuilAtteint { get; }

    public bool InformationPlafond { get; }

    public IReadOnlyList<string> Effacements { get; }

    public Niveau? NiveauSignale => InformationPlafond ? Niveau.Information : null;
}
