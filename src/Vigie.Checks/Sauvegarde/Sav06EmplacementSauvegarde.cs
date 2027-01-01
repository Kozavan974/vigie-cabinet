using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Sauvegarde;

public sealed class Sav06EmplacementSauvegarde : ControleSauvegarde
{
    public Sav06EmplacementSauvegarde(ISourceFaitsSauvegarde source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "SAV-06";

    protected override ResultatControle Evaluer(FaitsSauvegarde faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (!string.IsNullOrWhiteSpace(faits.NoteMyIni))
        {
            details["note"] = faits.NoteMyIni;
        }

        if (!string.IsNullOrWhiteSpace(faits.Datadir))
        {
            details["datadir"] = CheminAffiche(faits, faits.Datadir);
        }

        if (!string.IsNullOrWhiteSpace(faits.CheminDerniereSauvegarde))
        {
            details["dossier"] = CheminAffiche(faits, faits.CheminDerniereSauvegarde);
        }

        var cloud = !string.IsNullOrWhiteSpace(faits.ServiceCloud);
        if (cloud)
        {
            details["service"] = faits.ServiceCloud;
        }

        var memeDisque = false;
        var disquesConnus = faits.DisquesSauvegarde is { Count: > 0 }
            && faits.DisquesDonnees is { Count: > 0 };
        if (disquesConnus)
        {
            foreach (var n in faits.DisquesSauvegarde!)
            {
                if (faits.DisquesDonnees!.Contains(n))
                {
                    memeDisque = true;
                    break;
                }
            }

            details["disques_sauvegarde"] = faits.DisquesSauvegarde;
            details["disques_donnees"] = faits.DisquesDonnees;
        }

        if (cloud && memeDisque)
        {
            details["cas"] = "disque_et_cloud";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (cloud)
        {
            details["cas"] = "cloud";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (memeDisque)
        {
            details["cas"] = "meme_disque";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (!disquesConnus)
        {
            details["cas"] = "disques_inconnus";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        details["cas"] = "ok";
        return Resultat(Niveau.EnOrdre, maintenant, details);
    }
}
