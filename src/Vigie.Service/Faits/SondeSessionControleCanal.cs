using System.Text.Json;
using Vigie.Core;
using Vigie.Core.Canal;
using Vigie.Core.Faits;
using Vigie.Core.Stockage;
using Vigie.Service.Canal;

namespace Vigie.Service.Faits;

/// <summary>
/// Demande NET-08 et NET-09 à l’icône de la session ciblée.
/// </summary>
public sealed class SondeSessionControleCanal : ISondeSessionControle
{
    private readonly Func<ServeurCanal?> _canal;
    private readonly Func<EtatPoste> _lireEtat;

    public SondeSessionControleCanal(Func<ServeurCanal?> canal, Func<EtatPoste> lireEtat)
    {
        _canal = canal;
        _lireEtat = lireEtat;
    }

    public LectureSessionNet08 LireNet08()
    {
        if (!RoleClient())
        {
            return new LectureSessionNet08();
        }

        var reponse = Demander("NET-08");
        if (reponse is null)
        {
            return new LectureSessionNet08();
        }

        var details = reponse.Value.Details;
        return new LectureSessionNet08
        {
            Repondu = true,
            CheminReseauVide = LireBool(details, "cheminReseauVide"),
            CheminMedAbsent = LireBool(details, "cheminMedAbsent"),
            AccesCheminReseauOk = LireBool(details, "accesCheminReseauOk"),
            AccesCheminMedOk = LireBool(details, "accesCheminMedOk"),
            CodeErreurCheminReseau = LireTexte(details, "codeErreurCheminReseau"),
            CodeErreurCheminMed = LireTexte(details, "codeErreurCheminMed"),
        };
    }

    public LectureSessionNet09 LireNet09()
    {
        if (!RoleClient())
        {
            return new LectureSessionNet09();
        }

        var reponse = Demander("NET-09");
        if (reponse is null)
        {
            return new LectureSessionNet09();
        }

        var details = reponse.Value.Details;
        return new LectureSessionNet09
        {
            Repondu = true,
            CopiePresente = LireBool(details, "copiePresente"),
            ServerName = LireTexte(details, "serverName"),
            CheminReseau = LireTexte(details, "cheminReseau"),
            Version = LireTexte(details, "version"),
        };
    }

    private bool RoleClient()
    {
        var role = _lireEtat().Role;
        return role is "posteCabinet" or "posteADistance";
    }

    private (Niveau Niveau, Dictionary<string, object?> Details)? Demander(string code)
    {
        var canal = _canal();
        if (canal is null)
        {
            return null;
        }

        return canal.DemanderControleSession(code);
    }

    private static bool LireBool(IReadOnlyDictionary<string, object?> details, string cle) =>
        details.TryGetValue(cle, out var v) && v is true;

    private static string? LireTexte(IReadOnlyDictionary<string, object?> details, string cle) =>
        details.TryGetValue(cle, out var v) ? v as string : null;
}
