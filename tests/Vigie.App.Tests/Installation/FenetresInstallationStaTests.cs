using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Vigie.App.Installation;
using Vigie.Core.Almapro;
using Vigie.Core.Role;
using Vigie.Core.Stockage;
using Vigie.Service.Installation;

namespace Vigie.App.Tests.Installation;

[Collection("Wpf")]
public sealed class FenetresInstallationStaTests
{
    [Fact]
    public void Fenetre_desinstallation_active_les_liaisons_sans_exception()
    {
        FilSta.Executer(() =>
        {
            var modele = new FenetreDesinstallationVueModele(
                new ArgumentsLancement { Mode = ModeLancement.Desinstaller },
                aDesFichiers: true,
                estServeur: false);
            var fenetre = new FenetreDesinstallation(modele);
            try
            {
                fenetre.Show();
                fenetre.UpdateLayout();
                Assert.True(modele.GarderCoche);
                Assert.False(modele.SupprimerCoche);
                modele.Supprimer.Execute(null);
                fenetre.UpdateLayout();
                Assert.False(modele.GarderCoche);
                Assert.True(modele.SupprimerCoche);
                Assert.NotNull(fenetre.Icon);
                var lancer = Assert.IsType<Button>(fenetre.FindName("BoutonLancer"));
                var annuler = Assert.IsType<Button>(fenetre.FindName("BoutonAnnuler"));
                var fermer = Assert.IsType<Button>(fenetre.FindName("BoutonFermer"));
                Assert.Equal(Visibility.Visible, lancer.Visibility);
                Assert.Equal(Visibility.Visible, annuler.Visibility);
                Assert.Equal(Visibility.Collapsed, fermer.Visibility);
                Assert.True(modele.Executer());
                fenetre.UpdateLayout();
                Assert.Equal(Visibility.Collapsed, lancer.Visibility);
                Assert.Equal(Visibility.Collapsed, annuler.Visibility);
                Assert.Equal(Visibility.Visible, fermer.Visibility);
                Assert.DoesNotContain("a été retiré", modele.CompteRendu, StringComparison.Ordinal);
            }
            finally
            {
                fenetre.Close();
            }
        });
    }

    [Fact]
    public void Fenetre_installation_active_les_liaisons_sans_exception()
    {
        FilSta.Executer(() =>
        {
            var modele = new FenetreInstallationVueModele(
                new ArgumentsLancement { Mode = ModeLancement.Installer },
                () => ResultatDetectionRole.RoleTrouve("posteUnique", 3),
                () => new LectureMedicalProject { FichierPresent = false });
            var fenetre = new FenetreInstallation(modele);
            try
            {
                fenetre.Show();
                fenetre.UpdateLayout();
                modele.Compris = true;
                fenetre.UpdateLayout();
                Assert.True(modele.Compris);
                var continuer = Assert.IsType<Button>(fenetre.FindName("BoutonContinuer"));
                Assert.Equal(
                    System.Windows.Media.Colors.White,
                    Assert.IsType<System.Windows.Media.SolidColorBrush>(continuer.Foreground).Color);
            }
            finally
            {
                fenetre.Close();
            }
        });
    }

    [Fact]
    public void Poste_cabinet_serveur_detecte_montre_le_code_cabinet()
    {
        VerifierEtapeAppairageVisible(() => "192.168.7.128", null, "192.168.7.128");
    }

    [Fact]
    public void Poste_cabinet_sans_serveur_montre_le_code_cabinet()
    {
        VerifierEtapeAppairageVisible(() => null, null, adresseAttendue: null);
    }

    [Fact]
    public void Poste_cabinet_reprise_montre_le_code_cabinet()
    {
        var etat = EtatPoste.CreerDefaut();
        etat.Role = "posteCabinet";
        etat.Appairage.Relie = false;
        etat.Appairage.AdresseServeur = "192.168.7.128";
        VerifierEtapeAppairageVisible(() => null, () => etat, "192.168.7.128");
    }

    [Fact]
    public void Poste_cabinet_non_relie_ne_montre_pas_installation_verifiee()
    {
        FilSta.Executer(() =>
        {
            var modele = new FenetreInstallationVueModele(
                new ArgumentsLancement { Mode = ModeLancement.Installer },
                () => ResultatDetectionRole.RoleTrouve("posteCabinet", 4),
                () => new LectureMedicalProject { FichierPresent = false },
                adresseServeur: () => "192.168.7.128",
                executerInstallation: _ => new ResultatInstallation { Ok = true });
            var fenetre = new FenetreInstallation(modele);
            try
            {
                fenetre.Show();
                modele.Compris = true;
                FilSta.Attendre(modele.AvancerPourEssaiAsync());
                modele.ChoisirRole.Execute("posteCabinet");
                FilSta.Attendre(modele.AvancerPourEssaiAsync());
                modele.NomPoste = "CLIENT-LABO";
                FilSta.Attendre(modele.AvancerPourEssaiAsync());
                FilSta.Attendre(modele.AvancerPourEssaiAsync());
                fenetre.UpdateLayout();

                var code = Assert.IsType<PasswordBox>(fenetre.FindName("CodeCabinet"));
                Assert.Equal(3, modele.Etape);
                Assert.True(modele.AfficherRelier);
                Assert.False(modele.AfficherResultat);
                Assert.Equal(Visibility.Visible, code.Visibility);
                Assert.DoesNotContain("Installation vérifiée", modele.Message, StringComparison.Ordinal);
                Assert.False(modele.CodeVisible);
                var clair = Assert.IsType<TextBox>(fenetre.FindName("ChampCodeClair"));
                Assert.Equal(Visibility.Collapsed, clair.Visibility);
                modele.CodeSaisi = "KQ-4821";
                modele.CodeVisible = true;
                fenetre.UpdateLayout();
                Assert.Equal(Visibility.Visible, clair.Visibility);
                Assert.Equal(Visibility.Collapsed, code.Visibility);
                Assert.Equal("KQ-4821", clair.Text);
                modele.CodeVisible = false;
                fenetre.UpdateLayout();
                Assert.Equal(Visibility.Visible, code.Visibility);
                Assert.Equal(Visibility.Collapsed, clair.Visibility);
            }
            finally
            {
                fenetre.Close();
            }
        });
    }

    private static void VerifierEtapeAppairageVisible(
        Func<string?> adresseServeur,
        Func<EtatPoste?>? lireEtat,
        string? adresseAttendue)
    {
        FilSta.Executer(() =>
        {
            var modele = new FenetreInstallationVueModele(
                new ArgumentsLancement { Mode = ModeLancement.Installer },
                () => ResultatDetectionRole.RoleTrouve("posteCabinet", 4),
                () => new LectureMedicalProject { FichierPresent = false },
                adresseServeur: adresseServeur,
                executerInstallation: _ => new ResultatInstallation { Ok = true },
                lireEtat: lireEtat);
            var fenetre = new FenetreInstallation(modele);
            try
            {
                fenetre.Show();
                modele.Compris = true;
                FilSta.Attendre(modele.AvancerPourEssaiAsync());
                modele.ChoisirRole.Execute("posteCabinet");
                FilSta.Attendre(modele.AvancerPourEssaiAsync());
                modele.NomPoste = "CLIENT-LABO";
                FilSta.Attendre(modele.AvancerPourEssaiAsync());
                fenetre.UpdateLayout();
                fenetre.Dispatcher.Invoke(() => { }, DispatcherPriority.DataBind);

                Assert.Equal(3, modele.Etape);
                Assert.Equal("posteCabinet", modele.Role);
                Assert.True(modele.AfficherRelier, "etape=" + modele.Etape + " role=" + modele.Role);
                Assert.False(modele.AfficherResultat);
                var panneau = Assert.IsType<StackPanel>(fenetre.FindName("PanneauRelier"));
                var adresse = Assert.IsType<TextBox>(fenetre.FindName("ChampAdresseRelier"));
                var code = Assert.IsType<PasswordBox>(fenetre.FindName("CodeCabinet"));
                Assert.Equal(Visibility.Visible, panneau.Visibility);
                Assert.Equal(Visibility.Visible, adresse.Visibility);
                Assert.Equal(Visibility.Visible, code.Visibility);
                Assert.True(adresse.IsEnabled);
                Assert.True(code.IsEnabled);
                Assert.True(adresse.IsVisible);
                Assert.True(code.IsVisible);
                if (adresseAttendue is null)
                {
                    Assert.True(string.IsNullOrWhiteSpace(modele.Adresse));
                }
                else
                {
                    Assert.Equal(adresseAttendue, modele.Adresse);
                    Assert.Equal(adresseAttendue, adresse.Text);
                }
            }
            finally
            {
                fenetre.Close();
            }
        });
    }
}

[CollectionDefinition("Wpf", DisableParallelization = true)]
public sealed class CollectionWpf;

internal static class FilSta
{
    private static readonly Dispatcher Dispatcher = Demarrer();

    public static void Executer(Action action)
    {
        Exception? erreur = null;
        Dispatcher.Invoke(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                erreur = ex;
            }
        });
        Assert.Null(erreur);
    }

    public static void Attendre(Task tache)
    {
        var cadre = new DispatcherFrame();
        tache.ContinueWith(
            _ => cadre.Continue = false,
            CancellationToken.None,
            TaskContinuationOptions.None,
            TaskScheduler.FromCurrentSynchronizationContext());
        Dispatcher.PushFrame(cadre);
        tache.GetAwaiter().GetResult();
    }

    private static Dispatcher Demarrer()
    {
        Dispatcher? dispatcher = null;
        using var pret = new ManualResetEventSlim(false);
        var fil = new Thread(() =>
        {
            if (Application.Current is null)
            {
                var app = new App();
                app.InitializeComponent();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            }

            dispatcher = Dispatcher.CurrentDispatcher;
            pret.Set();
            Dispatcher.Run();
        })
        {
            IsBackground = true,
            Name = "Vigie.EssaiSta",
        };
        fil.SetApartmentState(ApartmentState.STA);
        fil.Start();
        Assert.True(pret.Wait(TimeSpan.FromSeconds(10)), "Le fil STA n'a pas démarré.");
        return dispatcher!;
    }
}
