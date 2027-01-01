using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Almapro;

public sealed class Alm03PartageAlmapro : ControleAlmaPro
{
    public Alm03PartageAlmapro(ISourceFaitsAlmaPro source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "ALM-03";

    public override Cout Cout => Cout.Leger;

    public override RolePoste Roles => RolePoste.Serveur | RolePoste.PosteUnique;

    protected override ResultatControle Evaluer(FaitsAlmaPro faits, DateTimeOffset maintenant) =>
        EvaluerPartage(
            faits.EnumerationPartagesEchouee,
            faits.Partages,
            faits.DossierAlmapro,
            faits.DroitsNtfsAlmapro,
            maintenant);

    internal ResultatControle EvaluerPartage(
        bool enumerationEchouee,
        IReadOnlyList<PartageFaits> partages,
        string dossier,
        DroitsDossierFaits? droitsNtfs,
        DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (enumerationEchouee)
        {
            details["cas"] = "enumeration";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        PartageFaits? trouve = null;
        foreach (var partage in partages)
        {
            if (partage.Special)
            {
                continue;
            }

            if (AnalyseAlmaPro.CheminsEgaux(partage.Chemin, dossier))
            {
                trouve = partage;
                break;
            }
        }

        var partageOk = trouve is not null && AnalyseAlmaPro.DroitsSuffisants(trouve.Droits);
        var ntfsOk = AnalyseAlmaPro.DroitsSuffisants(droitsNtfs);
        details["partage"] = trouve is not null;
        details["droits_partage"] = partageOk;
        details["droits_dossier"] = ntfsOk;
        if (trouve is not null)
        {
            details["nom"] = trouve.Nom;
        }

        if (partageOk && ntfsOk)
        {
            details["cas"] = "ok";
            return Resultat(Niveau.EnOrdre, maintenant, details);
        }

        details["cas"] = "incomplet";
        return Resultat(Niveau.Probleme, maintenant, details);
    }
}
