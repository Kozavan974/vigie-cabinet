using Vigie.Core;
using Vigie.Core.Almapro;
using Vigie.Core.Faits;

namespace Vigie.Checks.Almapro;

public sealed class Alm07Version : ControleAlmaPro
{
    public Alm07Version(ISourceFaitsAlmaPro source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "ALM-07";

    public override Cout Cout => Cout.Leger;

    public override RolePoste Roles => RolePoste.Tous;

    protected override ResultatControle Evaluer(FaitsAlmaPro faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["cas"] = "information",
        };

        var version = VersionAlmaPro.Afficher(faits.VersionAlmaver)
            ?? VersionAlmaPro.Afficher(faits.VersionMedicalProject)
            ?? faits.VersionAlmaver
            ?? faits.VersionMedicalProject;
        if (!string.IsNullOrWhiteSpace(version))
        {
            details["version"] = version;
        }

        if (!string.IsNullOrWhiteSpace(faits.VersionAlmaver))
        {
            details["almaver"] = faits.VersionAlmaver;
        }

        if (!string.IsNullOrWhiteSpace(faits.VersionMedicalProject))
        {
            details["medical"] = faits.VersionMedicalProject;
        }

        var ecart = VersionAlmaPro.Comparer(faits.VersionAlmaver, faits.VersionMedicalProject);
        if (ecart is not null and not 0)
        {
            details["ecart"] = true;
        }

        if (faits.MedicalProjectNomDeRepli)
        {
            details["repli"] = true;
        }

        if (faits.FonctionsEssai.Count > 0)
        {
            details["fonctions"] = faits.FonctionsEssai;
        }

        if (!string.IsNullOrWhiteSpace(faits.VersionCopieProfil))
        {
            details["copie"] = faits.VersionCopieProfil;
        }

        return Resultat(Niveau.Information, maintenant, details);
    }
}
