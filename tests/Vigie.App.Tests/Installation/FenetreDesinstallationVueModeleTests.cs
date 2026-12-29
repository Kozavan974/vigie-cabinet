using System.IO;
using Vigie.App;
using Vigie.App.Installation;
using Vigie.Texts;

namespace Vigie.App.Tests.Installation;

public sealed class FenetreDesinstallationVueModeleTests
{
    [Fact]
    public void Avant_retrait_montre_les_boutons_et_aucun_message_retire()
    {
        var modele = new FenetreDesinstallationVueModele(
            new ArgumentsLancement { Mode = ModeLancement.Desinstaller },
            aDesFichiers: false,
            estServeur: true);

        Assert.True(modele.AfficherConfirmation);
        Assert.True(modele.AfficherBoutonsAvant);
        Assert.False(modele.AfficherBoutonFermer);
        Assert.True(modele.AfficherServeur);
        Assert.True(string.IsNullOrEmpty(modele.CompteRendu));
        Assert.DoesNotContain("a été retiré", modele.Resume, StringComparison.Ordinal);
        Assert.Equal(1, modele.CodeSortie);
    }

    [Fact]
    public void Liste_reste_en_securite_est_allegee()
    {
        var modele = new FenetreDesinstallationVueModele(
            new ArgumentsLancement { Mode = ModeLancement.Desinstaller },
            aDesFichiers: false,
            estServeur: false);

        Assert.Equal(Textes.Lire("desinstall.rapports"), modele.Rapports);
        Assert.Equal(Textes.Lire("desinstall.reste.reseau"), modele.ReglageReseau);
        Assert.Equal(Textes.Lire("desinstall.reste.almapro"), modele.ReglageAlmapro);
        Assert.False(Textes.Existe("desinstall.reste.decouverte"));
        Assert.False(Textes.Existe("desinstall.reste.antivirus"));
        Assert.False(Textes.Existe("desinstall.reste.heure"));
        Assert.DoesNotContain("découverte du réseau", modele.Rapports + modele.ReglageReseau + modele.ReglageAlmapro, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("exclusions de l'antivirus", modele.Rapports + modele.ReglageReseau + modele.ReglageAlmapro, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("heure locale du cabinet", modele.Rapports + modele.ReglageReseau + modele.ReglageAlmapro, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Avertissement_serveur_seulement_si_le_poste_est_serveur()
    {
        var serveur = new FenetreDesinstallationVueModele(
            new ArgumentsLancement { Mode = ModeLancement.Desinstaller },
            aDesFichiers: false,
            estServeur: true);
        var client = new FenetreDesinstallationVueModele(
            new ArgumentsLancement { Mode = ModeLancement.Desinstaller },
            aDesFichiers: false,
            estServeur: false);

        Assert.True(serveur.AfficherServeur);
        Assert.False(client.AfficherServeur);
        Assert.Equal(Textes.Lire("desinstall.titre_serveur"), serveur.TitreServeur);
    }

    [Fact]
    public void Apres_validation_masque_les_boutons_avant_et_n_annonce_pas_un_retrait_termine()
    {
        var modele = new FenetreDesinstallationVueModele(
            new ArgumentsLancement { Mode = ModeLancement.Desinstaller },
            aDesFichiers: true,
            estServeur: false);

        Assert.True(modele.Executer());
        Assert.False(modele.AfficherConfirmation);
        Assert.False(modele.AfficherBoutonsAvant);
        Assert.True(modele.AfficherBoutonFermer);
        Assert.False(modele.AfficherFichiers);
        Assert.Equal(0, modele.CodeSortie);
        Assert.Equal(Textes.Lire("desinstall.suite"), modele.CompteRendu);
        Assert.DoesNotContain("a été retiré", modele.CompteRendu, StringComparison.Ordinal);
        Assert.False(modele.Lancer.CanExecute(null));
    }

    [Fact]
    public void Second_appel_silencieux_apres_retrait_reussi_rend_zero()
    {
        var premier = new FenetreDesinstallationVueModele(
            new ArgumentsLancement { Mode = ModeLancement.Desinstaller },
            aDesFichiers: false,
            estServeur: false);
        Assert.True(premier.Executer());
        Assert.Equal(0, premier.CodeSortie);

        var second = new FenetreDesinstallationVueModele(
            new ArgumentsLancement { Mode = ModeLancement.Desinstaller, Silencieux = true },
            aDesFichiers: false,
            estServeur: false);
        Assert.True(second.Executer());
        Assert.Equal(0, second.CodeSortie);
    }

    [Fact]
    public void Annulation_garde_le_code_un()
    {
        var modele = new FenetreDesinstallationVueModele(
            new ArgumentsLancement { Mode = ModeLancement.Desinstaller },
            aDesFichiers: false,
            estServeur: false);
        Assert.Equal(1, modele.CodeSortie);
        Assert.True(modele.AfficherBoutonsAvant);
    }

    [Fact]
    public void Code_cabinet_masque_par_defaut_puis_affichable()
    {
        var modele = new FenetreInstallationVueModele(
            new ArgumentsLancement { Mode = ModeLancement.Installer },
            () => Vigie.Core.Role.ResultatDetectionRole.RoleTrouve("posteUnique", 3),
            () => new Vigie.Core.Almapro.LectureMedicalProject { FichierPresent = false });

        Assert.False(modele.CodeVisible);
        modele.CodeSaisi = "AB-1234";
        modele.CodeVisible = true;
        Assert.True(modele.CodeVisible);
        Assert.Equal("AB-1234", modele.CodeSaisi);
        modele.CodeVisible = false;
        Assert.False(modele.CodeVisible);
        Assert.Equal("AB-1234", modele.CodeSaisi);
    }

    [Fact]
    public void Icone_application_declaree_et_multi_tailles()
    {
        var racine = TrouverRacine();
        var csproj = File.ReadAllText(Path.Combine(racine, "src", "Vigie.App", "Vigie.App.csproj"));
        Assert.Contains("<ApplicationIcon>vigie.ico</ApplicationIcon>", csproj, StringComparison.Ordinal);

        var ico = Path.Combine(racine, "src", "Vigie.App", "vigie.ico");
        Assert.True(File.Exists(ico));
        var octets = File.ReadAllBytes(ico);
        Assert.True(octets.Length > 6);
        Assert.Equal(0, octets[0]);
        Assert.Equal(0, octets[1]);
        Assert.Equal(1, octets[2]);
        Assert.Equal(0, octets[3]);
        var nombre = octets[4] | (octets[5] << 8);
        Assert.True(nombre >= 5, "L'icône doit contenir plusieurs tailles.");

        var iss = File.ReadAllText(Path.Combine(racine, "installer", "vigie.iss"));
        Assert.Contains(@"UninstallDisplayIcon={app}\Vigie.App.exe,0", iss, StringComparison.Ordinal);
        Assert.Contains("/SILENT", iss, StringComparison.Ordinal);
        Assert.Contains("/VERYSILENT", iss, StringComparison.Ordinal);
        Assert.Contains("{uninstallexe}", iss, StringComparison.Ordinal);
        Assert.Contains("ewNoWait", iss, StringComparison.Ordinal);
        Assert.Contains("n''a pas pu lancer la fin du retrait", iss, StringComparison.Ordinal);
        Assert.Contains("ResultCode = 1", iss, StringComparison.Ordinal);
        Assert.Contains("ResultCode <> 0", iss, StringComparison.Ordinal);
        Assert.Contains("IntToStr(ResultCode)", iss, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "ewWaitUntilTerminated, ResultCode)) or (ResultCode <> 0)",
            iss,
            StringComparison.Ordinal);
    }

    private static string TrouverRacine()
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier is not null)
        {
            if (File.Exists(Path.Combine(dossier.FullName, "Vigie.slnx")))
            {
                return dossier.FullName;
            }

            dossier = dossier.Parent;
        }

        throw new InvalidOperationException("Racine du dépôt introuvable.");
    }
}
