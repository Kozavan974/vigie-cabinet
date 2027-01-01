using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Reseau;

public sealed class Net06ServeurJoignable : ControleReseau
{
    public Net06ServeurJoignable(ISourceFaitsReseau source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "NET-06";

    public override Contexte Contexte => Contexte.Service;

    public override RolePoste Roles => RolePoste.PosteCabinet | RolePoste.PosteADistance;

    protected override ResultatControle Evaluer(FaitsReseau faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (faits.HorsDuCabinet)
        {
            details["cas"] = "hors";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (faits.NomServeurIntrouvable)
        {
            details["cas"] = "nom";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (faits.ServeurJoignable || faits.TcpMysqlOk || faits.TcpSmbOk)
        {
            details["cas"] = "ok";
            return Resultat(Niveau.EnOrdre, maintenant, details);
        }

        if (faits.EchecTotalNet06 && faits.FenetreNet06Atteinte)
        {
            details["cas"] = "injoignable";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["cas"] = "attente";
        return Resultat(Niveau.NonVerifie, maintenant, details);
    }
}
