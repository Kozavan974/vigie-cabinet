using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Reseau;

public sealed class Net08AccesDossiers : ControleReseau
{
    public Net08AccesDossiers(ISourceFaitsReseau source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "NET-08";

    public override Contexte Contexte => Contexte.Session;

    public override RolePoste Roles => RolePoste.PosteCabinet | RolePoste.PosteADistance;

    protected override ResultatControle Evaluer(FaitsReseau faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (!faits.SessionOuverte || faits.SessionSansReponse)
        {
            details["cas"] = "session";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (faits.CheminMedAbsent)
        {
            details["cheminMedAbsent"] = true;
        }

        if (faits.CheminReseauVide)
        {
            details["cas"] = "cheminVide";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (!string.IsNullOrWhiteSpace(faits.CodeErreurCheminReseau))
        {
            details["codeWindows"] = faits.CodeErreurCheminReseau;
        }

        if (!string.IsNullOrWhiteSpace(faits.CodeErreurCheminMed))
        {
            details["codeWindowsMed"] = faits.CodeErreurCheminMed;
        }

        if (!faits.AccesCheminReseauOk || (!faits.CheminMedAbsent && !faits.AccesCheminMedOk))
        {
            details["cas"] = "acces";
            if (string.Equals(faits.CodeErreurCheminReseau, AnalyseReseau.CodeReseauIntrouvable, StringComparison.OrdinalIgnoreCase)
                || string.Equals(faits.CodeErreurCheminMed, AnalyseReseau.CodeReseauIntrouvable, StringComparison.OrdinalIgnoreCase))
            {
                details["indice"] = "NET-04";
            }

            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["cas"] = "ok";
        return Resultat(Niveau.EnOrdre, maintenant, details);
    }
}
