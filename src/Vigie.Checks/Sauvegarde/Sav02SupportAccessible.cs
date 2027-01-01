using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Sauvegarde;

public sealed class Sav02SupportAccessible : ControleSauvegarde
{
    public Sav02SupportAccessible(ISourceFaitsSauvegarde source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "SAV-02";

    protected override ResultatControle Evaluer(FaitsSauvegarde faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (faits.SourcesAnnoncees.Count == 0)
        {
            details["cas"] = "sans_source";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        var problemeLocal = false;
        var problemeUncAbsent = false;
        var nonVerifieUnc = false;
        var chemins = new List<string>();

        foreach (var source in faits.SourcesAnnoncees)
        {
            chemins.Add(CheminAffiche(faits, source.Chemin));
            if (source.Acces == AccesDossier.Accessible)
            {
                continue;
            }

            if (!source.EstUnc)
            {
                problemeLocal = true;
                details["acces_local"] = source.Acces.ToString();
                continue;
            }

            if (source.Acces == AccesDossier.Absent)
            {
                problemeUncAbsent = true;
            }
            else
            {
                nonVerifieUnc = true;
                details["acces_unc"] = source.Acces.ToString();
            }
        }

        details["sources"] = chemins;

        if (problemeLocal || problemeUncAbsent)
        {
            details["cas"] = "probleme";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (nonVerifieUnc)
        {
            details["cas"] = "unc";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        details["cas"] = "ok";
        return Resultat(Niveau.EnOrdre, maintenant, details);
    }
}
