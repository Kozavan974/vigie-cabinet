using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Reseau;

public sealed class Net01ProfilReseau : ControleReseau
{
    public Net01ProfilReseau(ISourceFaitsReseau source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "NET-01";

    public override Contexte Contexte => Contexte.Service;

    public override RolePoste Roles => RolePoste.Tous;

    protected override ResultatControle Evaluer(FaitsReseau faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (faits.Role == "posteADistance" && faits.CarteTailscaleAbsente)
        {
            details["cas"] = "tailscale";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (faits.CarteAbsente || faits.CategorieReseau is null)
        {
            details["cas"] = "carte";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        details["categorie"] = faits.CategorieReseau.Value;
        details["masque"] = faits.MasquePareFeu;
        if (faits.CategorieReseau == AnalyseReseau.CategoriePublique)
        {
            details["cas"] = "public";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["cas"] = "ok";
        return Resultat(Niveau.EnOrdre, maintenant, details);
    }
}
