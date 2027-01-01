using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Reseau;

public sealed class Net05PartageFichiers : ControleReseau
{
    public Net05PartageFichiers(ISourceFaitsReseau source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "NET-05";

    public override Contexte Contexte => Contexte.Service;

    public override RolePoste Roles => RolePoste.Tous;

    protected override ResultatControle Evaluer(FaitsReseau faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["groupe"] = faits.IdentifiantGroupePartage,
        };

        if (faits.Role == "posteADistance" && faits.CarteTailscaleAbsente)
        {
            details["cas"] = "tailscale";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (faits.CarteAbsente || faits.CategorieReseau is null || faits.LecturePareFeuEchouee)
        {
            details["cas"] = "lecture";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        details["groupeActif"] = faits.GroupePartageActif;
        if (faits.GroupePartageActif)
        {
            details["cas"] = "ok";
            return Resultat(Niveau.EnOrdre, maintenant, details);
        }

        if (faits.Role is "serveur")
        {
            details["cas"] = "bloque";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["cas"] = "client";
        return Resultat(Niveau.Information, maintenant, details);
    }
}
