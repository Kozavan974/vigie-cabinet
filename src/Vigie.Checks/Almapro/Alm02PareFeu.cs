using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Almapro;

public sealed class Alm02PareFeu : ControleAlmaPro
{
    public Alm02PareFeu(ISourceFaitsAlmaPro source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "ALM-02";

    public override Cout Cout => Cout.Leger;

    public override RolePoste Roles => RolePoste.Serveur | RolePoste.PosteUnique;

    protected override ResultatControle Evaluer(FaitsAlmaPro faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["port"] = faits.PortMysql,
        };

        if (faits.PareFeuTiersActif)
        {
            details["cas"] = "tiers";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (faits.LecturePareFeuEchouee)
        {
            details["cas"] = "lecture";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (!faits.PareFeuWindowsActif)
        {
            details["cas"] = "desactive";
            return Resultat(Niveau.EnOrdre, maintenant, details);
        }

        foreach (var regle in faits.ReglesPareFeu)
        {
            if (!AnalyseAlmaPro.RegleAutoriseMysql(
                    regle,
                    faits.PortMysql,
                    faits.ProfilPareFeuActif,
                    faits.AdresseLocale,
                    faits.PrefixeSousReseau))
            {
                continue;
            }

            details["cas"] = "ok";
            if (!string.IsNullOrWhiteSpace(regle.Nom)
                && regle.Nom.Contains("almapro", StringComparison.OrdinalIgnoreCase))
            {
                details["indice"] = regle.Nom;
            }

            return Resultat(Niveau.EnOrdre, maintenant, details);
        }

        details["cas"] = "bloque";
        return Resultat(Niveau.Probleme, maintenant, details);
    }
}
