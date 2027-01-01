using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Sauvegarde;

public sealed class Sav03EspaceSupport : ControleSauvegarde
{
    public Sav03EspaceSupport(ISourceFaitsSauvegarde source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "SAV-03";

    protected override ResultatControle Evaluer(FaitsSauvegarde faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (faits.TailleDerniereSauvegarde is not { } taille || taille <= 0)
        {
            details["cas"] = "taille_inconnue";
            if (faits.VersionTxtPresent)
            {
                details["version_txt"] = true;
            }

            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        details["taille"] = taille;
        if (faits.EspaceLibreOctets is not { } libre)
        {
            details["cas"] = "espace_inconnu";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        details["libre"] = libre;
        if (libre < taille)
        {
            details["cas"] = "probleme";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        var seuilSurveiller = (long)Math.Ceiling(taille * 1.5);
        if (libre < seuilSurveiller)
        {
            details["cas"] = "surveiller";
            return Resultat(Niveau.ASurveiller, maintenant, details);
        }

        details["cas"] = "ok";
        return Resultat(Niveau.EnOrdre, maintenant, details);
    }
}
