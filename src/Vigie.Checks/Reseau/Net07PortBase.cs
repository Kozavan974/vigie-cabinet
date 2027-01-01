using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Reseau;

public sealed class Net07PortBase : ControleReseau
{
    public Net07PortBase(ISourceFaitsReseau source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "NET-07";

    public override Contexte Contexte => Contexte.Service;

    public override RolePoste Roles => RolePoste.PosteCabinet | RolePoste.PosteADistance;

    protected override ResultatControle Evaluer(FaitsReseau faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["portMysql"] = faits.PortMysql,
        };
        if (!faits.PortMysqlRecu)
        {
            details["portDefaut"] = true;
        }

        if (faits.HorsDuCabinet)
        {
            details["cas"] = "hors";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (faits.TcpMysqlOk)
        {
            details["cas"] = "ok";
            return Resultat(Niveau.EnOrdre, maintenant, details);
        }

        if (faits.ServeurJoignable)
        {
            details["cas"] = "ferme";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["cas"] = "injoignable";
        return Resultat(Niveau.NonVerifie, maintenant, details);
    }
}
