namespace Vigie.Core;

public sealed class ResultatControle
{
    private static readonly IReadOnlyDictionary<string, string> DetailsVides =
        new Dictionary<string, string>(StringComparer.Ordinal);

    public ResultatControle(
        string code,
        Niveau niveau,
        DateTimeOffset mesureLe,
        Contexte contexte,
        bool aVerifierSurLePoste = false,
        IReadOnlyDictionary<string, string>? details = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
        Niveau = niveau;
        MesureLe = mesureLe;
        Contexte = contexte;
        AVerifierSurLePoste = aVerifierSurLePoste;
        Details = details ?? DetailsVides;
    }

    public string Code { get; }

    public Niveau Niveau { get; }

    public DateTimeOffset MesureLe { get; }

    public Contexte Contexte { get; }

    public bool AVerifierSurLePoste { get; }

    public IReadOnlyDictionary<string, string> Details { get; }

    public static ResultatControle NonVerifie(string code, Contexte contexte, DateTimeOffset mesureLe) =>
        new(code, Niveau.NonVerifie, mesureLe, contexte);
}
