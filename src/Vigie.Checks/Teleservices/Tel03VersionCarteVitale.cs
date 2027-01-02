using Vigie.Core;
using Vigie.Core.Almapro;
using Vigie.Core.Faits;

namespace Vigie.Checks.Teleservices;

public sealed class Tel03VersionCarteVitale : ControleTeleservices
{
    public Tel03VersionCarteVitale(ISourceFaitsTeleservices source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "TEL-03";

    protected override ResultatControle Evaluer(FaitsTeleservices faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        var version = PremierNonVide(faits.VersionAlmaver, faits.VersionMedicalProject);
        if (!string.IsNullOrWhiteSpace(version))
        {
            details["version"] = version;
        }

        if (string.IsNullOrWhiteSpace(faits.AlmaproMinForApCV)
            || !VersionAlmaPro.TryParser(faits.AlmaproMinForApCV, out _))
        {
            details["cas"] = "reference";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        details["minimum"] = faits.AlmaproMinForApCV;
        var compare = VersionAlmaPro.Comparer(version, faits.AlmaproMinForApCV);
        if (compare is null)
        {
            details["cas"] = "version";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (compare < 0)
        {
            details["cas"] = "ancienne";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["cas"] = "ok";
        return Resultat(Niveau.EnOrdre, maintenant, details);
    }

    private static string? PremierNonVide(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) ? a : (!string.IsNullOrWhiteSpace(b) ? b : null);
}
