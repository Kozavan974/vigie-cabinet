using System.Text.Json;

namespace Vigie.Core.Stockage;

public sealed class ResultatStocke
{
    public string Code { get; set; } = "";

    public Niveau Niveau { get; set; } = Niveau.NonVerifie;

    public DateTimeOffset MesureLe { get; set; }

    public Contexte Contexte { get; set; } = Contexte.Service;

    public bool AVerifierSurLePoste { get; set; }

    public string NomPoste { get; set; } = "";

    public Dictionary<string, JsonElement> Details { get; set; } = new(StringComparer.Ordinal);

    public bool EstValide() =>
        !string.IsNullOrWhiteSpace(Code) && !string.IsNullOrWhiteSpace(NomPoste);

    public static ResultatStocke NonVerifie(string code, string nomPoste, Contexte contexte, DateTimeOffset mesureLe) =>
        new()
        {
            Code = code,
            Niveau = Niveau.NonVerifie,
            NomPoste = nomPoste,
            Contexte = contexte,
            MesureLe = mesureLe,
        };

    public static ResultatStocke Depuis(ResultatControle resultat, string nomPoste)
    {
        var details = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var paire in resultat.Details)
        {
            details[paire.Key] = JsonSerializer.SerializeToElement(paire.Value);
        }

        return new ResultatStocke
        {
            Code = resultat.Code,
            Niveau = resultat.Niveau,
            MesureLe = resultat.MesureLe,
            Contexte = resultat.Contexte,
            AVerifierSurLePoste = resultat.AVerifierSurLePoste,
            NomPoste = resultat.NomPoste ?? nomPoste,
            Details = details,
        };
    }
}
