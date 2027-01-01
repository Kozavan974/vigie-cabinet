using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Sauvegarde;

public sealed class Sav04DossierConnu : ControleSauvegarde
{
    public Sav04DossierConnu(ISourceFaitsSauvegarde source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "SAV-04";

    protected override ResultatControle Evaluer(FaitsSauvegarde faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        var proposes = new List<string>();
        foreach (var dossier in faits.DossiersDetectes)
        {
            proposes.Add(CheminAffiche(faits, dossier));
        }

        if (proposes.Count > 0)
        {
            details["dossiers"] = proposes;
        }

        if (faits.SourcesAnnoncees.Count == 0 || faits.AucunFichierSauvegarde)
        {
            details["cas"] = "inconnu";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["cas"] = "ok";
        return Resultat(Niveau.EnOrdre, maintenant, details);
    }
}
