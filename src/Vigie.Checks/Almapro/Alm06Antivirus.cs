using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Almapro;

public sealed class Alm06Antivirus : ControleAlmaPro
{
    public Alm06Antivirus(ISourceFaitsAlmaPro source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "ALM-06";

    public override Cout Cout => Cout.Lourd;

    public override RolePoste Roles => RolePoste.Tous;

    protected override ResultatControle Evaluer(FaitsAlmaPro faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        DetectionDefenderFaits? detection = null;
        foreach (var d in faits.DetectionsDefender)
        {
            if (d.SousAlmapro)
            {
                detection = d;
                break;
            }
        }

        if (detection is not null)
        {
            details["cas"] = "quarantaine";
            if (!string.IsNullOrWhiteSpace(detection.NomMenace))
            {
                details["menace"] = detection.NomMenace;
            }

            if (detection.DateDetection is { } date)
            {
                details["date"] = date;
            }

            details["programme"] = faits.AlmaProV4Present;
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (!faits.AlmaProV4Present)
        {
            details["cas"] = "absent";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (faits.LectureDefenderEchouee)
        {
            details["cas"] = "lecture";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        details["cas"] = "ok";
        return Resultat(Niveau.EnOrdre, maintenant, details);
    }
}
