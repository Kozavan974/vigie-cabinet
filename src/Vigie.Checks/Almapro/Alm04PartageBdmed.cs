using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Almapro;

public sealed class Alm04PartageBdmed : ControleAlmaPro
{
    public Alm04PartageBdmed(ISourceFaitsAlmaPro source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "ALM-04";

    public override Cout Cout => Cout.Leger;

    public override RolePoste Roles => RolePoste.Serveur | RolePoste.PosteUnique;

    protected override ResultatControle Evaluer(FaitsAlmaPro faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (faits.CheminMedUncLocalAbsent || !faits.DossierBdmedPresent)
        {
            details["cas"] = "absent";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (faits.EnumerationPartagesEchouee)
        {
            details["cas"] = "enumeration";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        PartageFaits? trouve = null;
        foreach (var partage in faits.Partages)
        {
            if (partage.Special)
            {
                continue;
            }

            if (AnalyseAlmaPro.CheminsEgaux(partage.Chemin, faits.DossierBdmed))
            {
                trouve = partage;
                break;
            }
        }

        var partageOk = trouve is not null && AnalyseAlmaPro.DroitsSuffisants(trouve.Droits);
        var ntfsOk = AnalyseAlmaPro.DroitsSuffisants(faits.DroitsNtfsBdmed);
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
