using System.Windows;
using System.Windows.Threading;
using Vigie.App.Installation;
using Vigie.Core.Almapro;
using Vigie.Core.Role;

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
