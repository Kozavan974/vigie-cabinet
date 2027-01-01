using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Almapro;

public sealed class Alm11Bibliotheques : ControleAlmaPro
{
    public Alm11Bibliotheques(ISourceFaitsAlmaPro source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "ALM-11";

    public override Cout Cout => Cout.Lourd;

    public override RolePoste Roles => RolePoste.Tous;

    protected override ResultatControle Evaluer(FaitsAlmaPro faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (!faits.DossierAlmaproAccessible)
        {
            details["cas"] = "dossier";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (faits.AucunWdVm || faits.FamilleWinDev is null)
        {
            details["cas"] = "famille";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["famille"] = faits.FamilleWinDev.Value;
        var manquants = new List<string>();
        foreach (var nom in faits.FichiersFamilleManquants)
        {
            var sur = AnalyseAlmaPro.NomFichierSur(nom);
            if (!string.IsNullOrWhiteSpace(sur))
            {
                manquants.Add(sur);
            }
        }

        if (manquants.Count > 0)
        {
            details["manquants"] = manquants;
        }

        if (faits.VersionsFamilleIncoherentes)
        {
            details["versions"] = false;
        }

        details["dmp"] = faits.DmpConnectPresent;
        details["mss"] = faits.MssConnectPresent;

        if (manquants.Count > 0
            || faits.VersionsFamilleIncoherentes
            || !faits.DmpConnectPresent
            || !faits.MssConnectPresent)
        {
            details["cas"] = "incomplet";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["cas"] = "ok";
        return Resultat(Niveau.EnOrdre, maintenant, details);
    }
}
