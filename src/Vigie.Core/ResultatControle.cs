namespace Vigie.Core;

public sealed class ResultatControle
{
    internal static readonly IReadOnlyDictionary<string, object?> DetailsVides =
        new Dictionary<string, object?>(StringComparer.Ordinal);

    public ResultatControle(
        string code,
        Niveau niveau,
        DateTimeOffset mesureLe,
        Contexte contexte,
        bool aVerifierSurLePoste = false,
        IReadOnlyDictionary<string, string>? details = null,
        string? nomPoste = null)
        : this(code, niveau, mesureLe, contexte, aVerifierSurLePoste, FiltreDetails.DepuisChaines(details), nomPoste)
    {
    }

    public ResultatControle(
        string code,
        Niveau niveau,
        DateTimeOffset mesureLe,
        Contexte contexte,
        bool aVerifierSurLePoste,
        IReadOnlyDictionary<string, object?>? details,
        string? nomPoste = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
        Niveau = niveau;
        MesureLe = mesureLe;
        Contexte = contexte;
        AVerifierSurLePoste = niveau == Niveau.AVerifierSurLePoste;
        Details = FiltreDetails.Filtrer(details);
        NomPoste = nomPoste;
    }

    public string Code { get; }

    public Niveau Niveau { get; }

    public DateTimeOffset MesureLe { get; }

    public Contexte Contexte { get; }

    public bool AVerifierSurLePoste { get; }

    public IReadOnlyDictionary<string, object?> Details { get; }

    public string? NomPoste { get; }

    public bool CompteCommeReussi => Niveau.CompteCommeReussi();

    public static ResultatControle NonVerifie(string code, Contexte contexte, DateTimeOffset mesureLe) =>
        new(code, Niveau.NonVerifie, mesureLe, contexte, aVerifierSurLePoste: false, details: (IReadOnlyDictionary<string, object?>?)null);

    public static ResultatControle SansObjet(string code, Contexte contexte, DateTimeOffset mesureLe) =>
        new(code, Niveau.SansObjet, mesureLe, contexte, aVerifierSurLePoste: false, details: (IReadOnlyDictionary<string, object?>?)null);

    public static ResultatControle CreerAVerifierSurLePoste(string code, Contexte contexte, DateTimeOffset mesureLe) =>
        new(code, Niveau.AVerifierSurLePoste, mesureLe, contexte, aVerifierSurLePoste: true, details: (IReadOnlyDictionary<string, object?>?)null);
}
