using Vigie.App;
using Vigie.App.Installation;
using Vigie.App.Presentation;
using Vigie.App.Services;
using Vigie.Core.Almapro;
using Vigie.Core.Role;
using Vigie.Service.Installation;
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
        Assert.True(Textes.Existe("install.sauvegarde.facultatif"));
        Assert.True(Textes.Existe("install.sauvegarde.parcourir"));
        Assert.True(Textes.Existe("install.role.manquant"));
        Assert.True(Textes.Existe("install.heure.manquant"));
        Assert.True(Textes.Existe("install.serveur_travail.manquant"));
        Assert.True(Textes.Existe("install.echec"));
        Assert.True(Textes.Existe("install.code_non_verifie"));
        Assert.True(Textes.Existe("install.code_illisible"));
        Assert.True(Textes.Existe("icone.menu.fermer"));
        Assert.True(Textes.Existe("app.fermer"));
        Assert.True(Textes.Existe("desinstall.incomplet"));
        Assert.True(Textes.Existe("desinstall.programmes_ouverts"));
        Assert.True(Textes.Existe("install.compris.manquant"));
        Assert.Contains("Dr L. Cruanes", Textes.Lire("a_propos.editeur"), StringComparison.Ordinal);
        Assert.Contains("laurent.cruanes@gmail.com", Textes.Lire("a_propos.contact"), StringComparison.Ordinal);
        Assert.Contains("Kozavan974/vigie-cabinet", Textes.Lire("a_propos.depot"), StringComparison.Ordinal);
        Assert.Contains("facultative", Textes.Lire("install.sauvegarde.inconnu"), StringComparison.OrdinalIgnoreCase);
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
        Assert.False(modele.AfficherCorrigerRole);
        Assert.Equal(Textes.Lire("install.role.question_simple"), modele.Message);
    }

    [Fact]
    public async Task Corriger_role_visible_seulement_si_role_detecte()
    {
        var detecte = Creer(ResultatDetectionRole.RoleTrouve("serveur", 2));
        detecte.Compris = true;
        await detecte.AvancerPourEssaiAsync();
        Assert.Equal(1, detecte.Etape);
        Assert.True(detecte.AfficherCorrigerRole);
        detecte.CorrigerRole.Execute(null);
        Assert.False(detecte.AfficherCorrigerRole);
        Assert.True(detecte.AfficherChoixManuel);

        var demande = Creer(ResultatDetectionRole.Demander(6));
        demande.Compris = true;
        await demande.AvancerPourEssaiAsync();
        Assert.Equal(1, demande.Etape);
        Assert.False(demande.AfficherCorrigerRole);
        Assert.True(demande.AfficherChoixManuel);
    }

    [Fact]
    public async Task Scenario_labo_serveur_passe_a_l_installation()
    {
        DemandeInstallation? recue = null;
        var modele = Creer(
            ResultatDetectionRole.Demander(6),
            demande =>
            {
                recue = demande;
                return new ResultatInstallation { Ok = true, CodeCabinet = "LI-1234" };
            });

        await AllerJusquAuxInfosServeurAsync(modele);
        modele.NomCabinet = "Cabinet des Lilas";
        modele.NomPoste = "SERVEUR-LABO";
        modele.HeureConfirmee = true;
        modele.DossierSauvegarde = "";
        await modele.AvancerPourEssaiAsync();

        Assert.NotNull(recue);
        Assert.Equal("serveur", recue!.Role);
        Assert.Equal("Cabinet des Lilas", recue.NomCabinet);
        Assert.Equal("SERVEUR-LABO", recue.NomPoste);
        Assert.Null(recue.DossierSauvegardeAlmapro);
        Assert.True(modele.AfficherResultat);
        Assert.Equal(3, modele.Etape);
        Assert.False(modele.AfficherBlocage);
    }

    [Fact]
    public async Task Scenario_labo_accepte_un_dossier_de_sauvegardes()
    {
        DemandeInstallation? recue = null;
        var modele = Creer(
            ResultatDetectionRole.Demander(6),
            demande =>
            {
                recue = demande;
                return new ResultatInstallation { Ok = true, CodeCabinet = "LI-1234" };
            });

        await AllerJusquAuxInfosServeurAsync(modele);
        modele.NomCabinet = "Cabinet des Lilas";
        modele.NomPoste = "SERVEUR-LABO";
        modele.HeureConfirmee = true;
        modele.DossierSauvegarde = @"D:\Sauvegardes";
        await modele.AvancerPourEssaiAsync();

        Assert.Equal(@"D:\Sauvegardes", recue!.DossierSauvegardeAlmapro);
        Assert.True(modele.AfficherResultat);
    }

    [Fact]
    public async Task Blocage_usage_serveur_non_choisi()
    {
        var modele = Creer(ResultatDetectionRole.Demander(6));
        await AllerJusquAuxInfosAsync(modele, "serveur");
        modele.NomCabinet = "Cabinet des Lilas";
        modele.NomPoste = "SERVEUR-LABO";
        modele.HeureConfirmee = true;
        await modele.AvancerPourEssaiAsync();

        Assert.Equal(2, modele.Etape);
        Assert.Equal(Textes.Lire("install.serveur_travail.manquant"), modele.MessageBlocage);
        Assert.True(modele.AfficherBlocage);
    }

    [Fact]
    public async Task Blocage_nom_cabinet_vide()
    {
        var modele = Creer(ResultatDetectionRole.Demander(6));
        await AllerJusquAuxInfosServeurAsync(modele);
        modele.NomCabinet = "";
        modele.NomPoste = "SERVEUR-LABO";
        modele.HeureConfirmee = true;
        await modele.AvancerPourEssaiAsync();

        Assert.Equal(2, modele.Etape);
        Assert.Equal(Textes.Lire("install.nom_cabinet.manquant"), modele.MessageBlocage);
    }

    [Fact]
    public async Task Blocage_nom_poste_incorrect()
    {
        var modele = Creer(ResultatDetectionRole.Demander(6));
        await AllerJusquAuxInfosServeurAsync(modele);
        modele.NomCabinet = "Cabinet des Lilas";
        modele.NomPoste = "SERVEUR_LABO";
        modele.HeureConfirmee = true;
        await modele.AvancerPourEssaiAsync();

        Assert.Equal(2, modele.Etape);
        Assert.Equal(Textes.Lire("install.nom_poste.a_corriger"), modele.MessageBlocage);
    }

    [Fact]
    public async Task Blocage_heure_non_confirmee()
    {
        var modele = Creer(ResultatDetectionRole.Demander(6));
        await AllerJusquAuxInfosServeurAsync(modele);
        modele.NomCabinet = "Cabinet des Lilas";
        modele.NomPoste = "SERVEUR-LABO";
        modele.HeureConfirmee = false;
        await modele.AvancerPourEssaiAsync();

        Assert.Equal(2, modele.Etape);
        Assert.Equal(Textes.Lire("install.heure.manquant"), modele.MessageBlocage);
    }

    [Fact]
    public async Task Erreur_moteur_installation_affichee()
    {
        var modele = Creer(
            ResultatDetectionRole.Demander(6),
            _ => new ResultatInstallation
            {
                Ok = false,
                Motif = "interrompu",
                Etapes = ["elevation", "acl"],
            });

        await AllerJusquAuxInfosServeurAsync(modele);
        modele.NomCabinet = "Cabinet des Lilas";
        modele.NomPoste = "SERVEUR-LABO";
        modele.HeureConfirmee = true;
        await modele.AvancerPourEssaiAsync();

        Assert.Equal(2, modele.Etape);
        Assert.True(modele.AfficherBlocage);
        Assert.Equal(Textes.Lire("install.echec"), modele.MessageBlocage);
        Assert.True(modele.AfficherDetailsErreur);
        Assert.Contains("interrompu", modele.DetailsErreur, StringComparison.Ordinal);
        Assert.Equal(1, modele.CodeSortie);
    }

    [Fact]
    public async Task Code_cabinet_affiche_si_verification_incomplete()
    {
        var modele = Creer(
            ResultatDetectionRole.RoleTrouve("serveur", 1),
            _ => new ResultatInstallation
            {
                Ok = false,
                Motif = "verification",
                CodeCabinet = "LI-1234",
                Verification = new ResultatVerificationInstallation
                {
                    Ok = false,
                    Points =
                    [
                        new PointVerification { Cle = "verif.icone", Niveau = Vigie.Core.Niveau.Probleme },
                    ],
                },
            });

        await AllerJusquAuxInfosServeurAsync(modele);
        modele.NomCabinet = "Cabinet des Lilas";
        modele.NomPoste = "SERVEUR-LABO";
        modele.HeureConfirmee = true;
        await modele.AvancerPourEssaiAsync();

        Assert.Equal(3, modele.Etape);
        Assert.True(modele.AfficherCodeServeur);
        Assert.Equal("LI-1234", modele.CodeAffiche);
        Assert.Contains("pas encore complètement vérifiée", modele.Message, StringComparison.Ordinal);
        Assert.Contains("verif.icone", modele.DetailsErreur, StringComparison.Ordinal);
        Assert.Equal(1, modele.CodeSortie);
    }

    [Fact]
    public void Choix_role_et_usage_notifient_la_selection()
    {
        var modele = Creer(ResultatDetectionRole.Demander(6));
        modele.DetecterRole();
        modele.ChoisirRole.Execute("serveur");
        Assert.Equal("serveur", modele.Role);
        Assert.Contains(modele.ChoixRoles, c => c.Role == "serveur" && c.EstChoisi);
        Assert.DoesNotContain(modele.ChoixRoles, c => c.Role != "serveur" && c.EstChoisi);

        modele.ServeurTravailOuiChoisi = true;
        Assert.True(modele.ServeurAussiTravail);
        Assert.True(modele.ServeurTravailOuiChoisi);
        Assert.False(modele.ServeurTravailNonChoisi);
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

    private static async Task AllerJusquAuxInfosServeurAsync(FenetreInstallationVueModele modele)
    {
        await AllerJusquAuxInfosAsync(modele, "serveur");
        modele.ServeurAussiTravail = true;
    }

    private static async Task AllerJusquAuxInfosAsync(FenetreInstallationVueModele modele, string role)
    {
        modele.Compris = true;
        await modele.AvancerPourEssaiAsync();
        Assert.Equal(1, modele.Etape);
        modele.ChoisirRole.Execute(role);
        await modele.AvancerPourEssaiAsync();
        Assert.Equal(2, modele.Etape);
        Assert.True(modele.AfficherInfos);
    }

    private static FenetreInstallationVueModele Creer(
        ResultatDetectionRole detection,
        Func<DemandeInstallation, ResultatInstallation>? executerInstallation = null) =>
        new(
            new ArgumentsLancement { Mode = ModeLancement.Installer, Silencieux = true, Accepte = true },
            () => detection,
            () => new LectureMedicalProject { FichierPresent = false },
            executerInstallation: executerInstallation);

    private sealed class LecteurEssai : ILecteurEtatLocal
    {
        public EtatLocalLu Lire() => new() { ServiceJoignable = false };
    }
}
