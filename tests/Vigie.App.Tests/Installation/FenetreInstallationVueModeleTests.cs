using Vigie.App;
using Vigie.App.Installation;
using Vigie.App.Presentation;
using Vigie.App.Services;
using Vigie.Core.Almapro;
using Vigie.Core.Role;
using Vigie.Texts;

namespace Vigie.App.Tests.Installation;

public sealed class FenetreInstallationVueModeleTests
{
    [Fact]
    public void Textes_installation_presents()
    {
        Assert.True(Textes.Existe("install.titre"));
        Assert.True(Textes.Existe("install.bienvenue"));
        Assert.True(Textes.Existe("relier.code"));
        Assert.True(Textes.Existe("desinstall.titre"));
        Assert.True(Textes.Existe("a_propos.editeur"));
        Assert.Contains("Dr L. Cruanes", Textes.Lire("a_propos.editeur"), StringComparison.Ordinal);
        Assert.Contains("laurent.cruanes@gmail.com", Textes.Lire("a_propos.contact"), StringComparison.Ordinal);
        Assert.Contains("Kozavan974/vigie-cabinet", Textes.Lire("a_propos.depot"), StringComparison.Ordinal);
    }

    [Fact]
    public void Silencieux_installe_le_role_detecte()
    {
        var modele = Creer(ResultatDetectionRole.RoleTrouve("posteUnique", 3));
        Assert.True(modele.ExecuterSilencieux());
        Assert.Equal(0, modele.CodeSortie);
        Assert.Equal("posteUnique", modele.Role);
    }

    [Fact]
    public void Detection_demande_le_role_si_doute()
    {
        var modele = Creer(ResultatDetectionRole.Demander(6));
        modele.DetecterRole();
        Assert.True(modele.AfficherChoixManuel);
        Assert.Equal(Textes.Lire("install.role.question_simple"), modele.Message);
    }

    [Fact]
    public void A_propos_mentionne_editeur_et_independance()
    {
        var modele = new FenetrePrincipaleVueModele(new LecteurEssai());
        Assert.Contains(Textes.Lire("commun.independance"), modele.APropos.Message, StringComparison.Ordinal);
        Assert.Contains("Dr L. Cruanes", modele.APropos.Message, StringComparison.Ordinal);
        Assert.Contains(Vigie.Core.Canal.VersionVigie.Courante, modele.APropos.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("KQ-", modele.TitreFenetre, StringComparison.Ordinal);
    }

    private static FenetreInstallationVueModele Creer(ResultatDetectionRole detection) =>
        new(
            new ArgumentsLancement { Mode = ModeLancement.Installer, Silencieux = true, Accepte = true },
            () => detection,
            () => new LectureMedicalProject { FichierPresent = false });

    private sealed class LecteurEssai : ILecteurEtatLocal
    {
        public EtatLocalLu Lire() => new() { ServiceJoignable = false };
    }
}
