using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Sauvegarde;

public sealed class Sav11ModuleAutonome : ControleSauvegarde
{
    public Sav11ModuleAutonome(ISourceFaitsSauvegarde source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "SAV-11";

    protected override ResultatControle Evaluer(FaitsSauvegarde faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["present"] = faits.ModulePresent,
            ["processus"] = faits.ModuleProcessus,
            ["inscrit"] = faits.ModuleInscritDemarrage,
            ["session"] = faits.SessionInteractiveOuverte,
        };

        if (!faits.ModulePresent)
        {
            details["cas"] = "absent";
            return Resultat(Niveau.ASurveiller, maintenant, details);
        }

        if (faits.ModuleProcessus)
        {
            details["cas"] = "ok";
            return Resultat(Niveau.EnOrdre, maintenant, details);
        }

        if (!faits.SessionInteractiveOuverte && faits.ModuleInscritDemarrage)
        {
            details["cas"] = "personne_connecte";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["cas"] = "arrete";
        return Resultat(Niveau.Probleme, maintenant, details);
    }
}
