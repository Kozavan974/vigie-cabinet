using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Almapro;

public sealed class Alm01BaseDemarree : ControleAlmaPro
{
    public Alm01BaseDemarree(ISourceFaitsAlmaPro source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "ALM-01";

    public override Cout Cout => Cout.Leger;

    public override RolePoste Roles => RolePoste.Serveur | RolePoste.PosteUnique;

    protected override ResultatControle Evaluer(FaitsAlmaPro faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (faits.EnumerationServicesEchouee)
        {
            details["cas"] = "enumeration";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (!faits.ServiceMysqlTrouve)
        {
            details["cas"] = "absente";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (!string.IsNullOrWhiteSpace(faits.NomServiceMysql))
        {
            details["service"] = faits.NomServiceMysql;
        }

        details["etat"] = faits.EtatServiceMysql;
        details["demarrage"] = faits.TypeDemarrageMysql;

        if (faits.EtatServiceMysql == AnalyseAlmaPro.EtatStartPending)
        {
            details["cas"] = "demarrage";
            return Resultat(Niveau.ASurveiller, maintenant, details);
        }

        if (faits.EtatServiceMysql != AnalyseAlmaPro.EtatRunning)
        {
            details["cas"] = "arretee";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (faits.TypeDemarrageMysql != AnalyseAlmaPro.DemarrageAuto)
        {
            details["cas"] = "manuel";
            return Resultat(Niveau.ASurveiller, maintenant, details);
        }

        details["cas"] = "ok";
        return Resultat(Niveau.EnOrdre, maintenant, details);
    }
}
