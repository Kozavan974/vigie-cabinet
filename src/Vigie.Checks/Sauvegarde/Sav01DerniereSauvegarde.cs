using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Sauvegarde;

public sealed class Sav01DerniereSauvegarde : ControleSauvegarde
{
    public Sav01DerniereSauvegarde(ISourceFaitsSauvegarde source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "SAV-01";

    protected override ResultatControle Evaluer(FaitsSauvegarde faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (faits.DateDerniereSauvegarde is { } date)
        {
            details["date"] = date;
        }

        if (faits.TailleDerniereSauvegarde is { } taille)
        {
            details["taille"] = taille;
        }

        if (!string.IsNullOrWhiteSpace(faits.VersionAlmaproSauvegarde))
        {
            details["version_sauvee"] = faits.VersionAlmaproSauvegarde;
        }

        if (!string.IsNullOrWhiteSpace(faits.VersionAlmaproServeur))
        {
            details["version_serveur"] = faits.VersionAlmaproServeur;
        }

        if (!string.IsNullOrWhiteSpace(faits.VersionAlmaproSauvegarde)
            && !string.IsNullOrWhiteSpace(faits.VersionAlmaproServeur))
        {
            details["versions_egales"] = string.Equals(
                faits.VersionAlmaproSauvegarde,
                faits.VersionAlmaproServeur,
                StringComparison.OrdinalIgnoreCase);
        }

        if (faits.SourcesAnnoncees.Count == 0 || faits.AucunFichierSauvegarde)
        {
            details["cas"] = faits.SourcesAnnoncees.Count == 0 ? "sans_source" : "sans_fichier";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (faits.DateDerniereSauvegarde is null)
        {
            details["cas"] = "sans_date";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        var historiqueCourt = HistoriqueInsuffisant(faits, maintenant);
        int jours;
        if (historiqueCourt)
        {
            jours = faits.JoursCalendairesDepuisSauvegarde;
            details["mode"] = "calendaire";
        }
        else
        {
            jours = faits.JoursOuvertureDepuisSauvegarde;
            details["mode"] = "ouverture";
        }

        details["jours"] = jours;
        details["jours_ouverture"] = faits.JoursOuvertureObserves;

        if (jours <= 0)
        {
            details["cas"] = "ok";
            return Resultat(Niveau.EnOrdre, maintenant, details);
        }

        if (historiqueCourt)
        {
            details["cas"] = "surveiller";
            return Resultat(Niveau.ASurveiller, maintenant, details);
        }

        if (jours >= faits.SeuilProblemeJours)
        {
            details["cas"] = "probleme";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (jours >= faits.SeuilSurveillerJours)
        {
            details["cas"] = "surveiller";
            return Resultat(Niveau.ASurveiller, maintenant, details);
        }

        details["cas"] = "ok";
        return Resultat(Niveau.EnOrdre, maintenant, details);
    }

    internal static bool HistoriqueInsuffisant(FaitsSauvegarde faits, DateTimeOffset maintenant)
    {
        if (faits.JoursOuvertureObserves <= 0)
        {
            return true;
        }

        if (faits.DebutHistoriqueActivite is not { } debut)
        {
            return true;
        }

        var jourNow = DateOnly.FromDateTime(maintenant.DateTime);
        try
        {
            var fuseau = TimeZoneInfo.FindSystemTimeZoneById(faits.FuseauId);
            jourNow = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(maintenant, fuseau).DateTime);
        }
        catch (TimeZoneNotFoundException)
        {
        }
        catch (InvalidTimeZoneException)
        {
        }

        return jourNow.DayNumber - debut.DayNumber < 14;
    }
}
