using Vigie.Core;
using Vigie.Core.Stockage;
using Vigie.Service.Installation;
using Vigie.Service.Reseau;

namespace Vigie.Service.Tests.Installation;

public sealed class VerificationInstallationTests
{
    [Fact]
    public void Cas_nominal_serveur()
    {
        var v = Creer(out var etat, role: "serveur", versionTest: true, signes: true);
        etat.Role = "serveur";
        var r = v.Executer(etat);
        Assert.True(r.Ok);
        Assert.All(r.Points.Take(5), p => Assert.True(p.Niveau is Niveau.EnOrdre or Niveau.SansObjet or Niveau.Information));
        Assert.Equal(Niveau.EnOrdre, r.Points[5].Niveau);
    }

    [Fact]
    public void Echec_service()
    {
        var ctx = Contexte();
        ctx.Service.Existe = false;
        var r = ctx.Verif(true).Executer(ctx.Etat("serveur"));
        Assert.False(r.Ok);
        Assert.Equal(Niveau.Probleme, r.Points[0].Niveau);
    }

    [Fact]
    public void Echec_acl_programme()
    {
        var ctx = Contexte();
        ctx.Acl.ProgrammeOk = false;
        var r = ctx.Verif(true).Executer(ctx.Etat("serveur"));
        Assert.Equal(Niveau.Probleme, r.Points[1].Niveau);
    }

    [Fact]
    public void Echec_acl_donnees()
    {
        var ctx = Contexte();
        ctx.Acl.DonneesOk = false;
        var r = ctx.Verif(true).Executer(ctx.Etat("serveur"));
        Assert.Equal(Niveau.Probleme, r.Points[2].Niveau);
    }

    [Fact]
    public void Echec_reseau_serveur()
    {
        var ctx = Contexte();
        ctx.Ecoute.Tcp = false;
        var r = ctx.Verif(true).Executer(ctx.Etat("serveur"));
        Assert.Equal(Niveau.Probleme, r.Points[3].Niveau);
    }

    [Fact]
    public void Echec_icone()
    {
        var ctx = Contexte();
        ctx.Canal.Ok = false;
        var r = ctx.Verif(true).Executer(ctx.Etat("serveur"));
        Assert.Equal(Niveau.Probleme, r.Points[4].Niveau);
    }

    [Fact]
    public void Echec_role()
    {
        var ctx = Contexte();
        var etat = ctx.Etat("serveur");
        etat.Role = "inconnu";
        var r = ctx.Verif(true).Executer(etat);
        Assert.Equal(Niveau.Probleme, r.Points[5].Niveau);
    }

    [Fact]
    public void Signature_absente_information_si_test()
    {
        var ctx = Contexte();
        ctx.Signature.Signes = false;
        var r = ctx.Verif(versionTest: true).Executer(ctx.Etat("serveur"));
        Assert.Equal(Niveau.Information, r.Points[1].Niveau);
        Assert.True(r.Ok);
    }

    [Fact]
    public void Signature_absente_probleme_si_publique()
    {
        var ctx = Contexte();
        ctx.Signature.Signes = false;
        var r = ctx.Verif(versionTest: false).Executer(ctx.Etat("serveur"));
        Assert.Equal(Niveau.Probleme, r.Points[1].Niveau);
        Assert.False(r.Ok);
    }

    private static VerificationInstallation Creer(out EtatPoste etat, string role, bool versionTest, bool signes)
    {
        var ctx = Contexte();
        ctx.Signature.Signes = signes;
        etat = ctx.Etat(role);
        return ctx.Verif(versionTest);
    }

    private static Ctx Contexte()
    {
        var ctx = new Ctx();
        ctx.Service.CreerEtConfigurer("x");
        ctx.Service.Demarrer();
        ctx.Acl.AppliquerSecrets("secrets");
        ctx.PareFeu.AppliquerReglesPermanentes([]);
        ctx.Ecoute.Tcp = true;
        ctx.Ecoute.Udp = true;
        ctx.Icone.Inscrire("tray");
        ctx.Canal.Ok = true;
        ctx.Signature.Signes = true;
        return ctx;
    }

    private sealed class Ctx
    {
        public ServiceMemoire Service { get; } = new();

        public AclMemoire Acl { get; } = new();

        public SignatureFixe Signature { get; } = new();

        public GestionnairePareFeuMemoire PareFeu { get; } = new();

        public EcouteFixe Ecoute { get; } = new();

        public IconeMemoire Icone { get; } = new();

        public CanalFixe Canal { get; } = new();

        public VerificationInstallation Verif(bool versionTest) => new(
            Service,
            Acl,
            Signature,
            PareFeu,
            Ecoute,
            Icone,
            Canal,
            TimeProvider.System,
            versionTest,
            "prog",
            "donnees");

        public EtatPoste Etat(string role)
        {
            var e = EtatPoste.CreerDefaut();
            e.Role = role;
            e.RoleDetecte = role;
            return e;
        }
    }
}
