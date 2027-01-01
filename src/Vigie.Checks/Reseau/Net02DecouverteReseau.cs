using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Reseau;

public sealed class Net02DecouverteReseau : ControleReseau
{
    public Net02DecouverteReseau(ISourceFaitsReseau source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "NET-02";

    public override Contexte Contexte => Contexte.Service;

    public override RolePoste Roles => RolePoste.Tous;

    protected override ResultatControle Evaluer(FaitsReseau faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["groupe"] = faits.IdentifiantGroupeDecouverte,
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

        if (faits.AccesScmEchoue)
        {
            details["cas"] = "scm";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        details["groupeActif"] = faits.GroupeDecouverteActif;
        details["fdResPub"] = faits.FdResPubDemarre;
        details["ssdpSrv"] = faits.SsdpSrvDemarre;

        if (!faits.GroupeDecouverteActif
            || !faits.FdResPubPresent
            || !faits.FdResPubDemarre
            || !faits.SsdpSrvPresent
            || !faits.SsdpSrvDemarre)
        {
            details["cas"] = "inactif";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["cas"] = "ok";
        return Resultat(Niveau.EnOrdre, maintenant, details);
    }
}
