using System.Windows;
using Vigie.App.Installation;
using Vigie.Core.Stockage;
using Vigie.Service.Installation;

namespace Vigie.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        var arguments = AnalyseurArguments.Lire(e.Args);
        switch (arguments.Mode)
        {
            case ModeLancement.Installer:
                Environment.ExitCode = LancerInstallation(arguments);
                Shutdown();
                return;
            case ModeLancement.Desinstaller:
                Environment.ExitCode = LancerDesinstallation(arguments);
                Shutdown();
                return;
            case ModeLancement.PreparerFichiers:
                Environment.ExitCode = PreparerFichiers();
                Shutdown();
                return;
            default:
                var fenetre = new MainWindow();
                fenetre.Show();
                break;
        }

        base.OnStartup(e);
    }

    private static int LancerInstallation(ArgumentsLancement arguments)
    {
        var programme = LimitesInstallation.DossierProgrammeParDefaut;
        var fabrique = FabriqueInstallation.CreerProduction(programme, MagasinVigie.RacineParDefaut);
        if (!fabrique.Elevation.EstEleve())
        {
            if (!arguments.Silencieux)
            {
                MessageBox.Show(
                    Vigie.Texts.Textes.Lire("install.non_eleve"),
                    Vigie.Texts.Textes.Lire("install.titre"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }

            return 2;
        }

        if (arguments.Silencieux)
        {
            if (!arguments.Accepte)
            {
                return 2;
            }

            var modele = FenetreInstallationVueModele.CreerProduction(fabrique, arguments);
            return modele.ExecuterSilencieux() ? 0 : 1;
        }

        var fenetre = new FenetreInstallation(FenetreInstallationVueModele.CreerProduction(fabrique, arguments));
        fenetre.ShowDialog();
        return fenetre.CodeSortie;
    }

    private static int LancerDesinstallation(ArgumentsLancement arguments)
    {
        var programme = LimitesInstallation.DossierProgrammeParDefaut;
        var fabrique = FabriqueInstallation.CreerProduction(programme, MagasinVigie.RacineParDefaut);
        if (!fabrique.Elevation.EstEleve())
        {
            if (!arguments.Silencieux)
            {
                MessageBox.Show(
                    Vigie.Texts.Textes.Lire("desinstall.non_eleve"),
                    Vigie.Texts.Textes.Lire("desinstall.titre"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }

            return 2;
        }

        var modele = FenetreDesinstallationVueModele.CreerProduction(fabrique, arguments);
        if (arguments.Silencieux)
        {
            return modele.Executer() ? 0 : 1;
        }

        var fenetre = new FenetreDesinstallation(modele);
        fenetre.ShowDialog();
        return fenetre.CodeSortie;
    }

    private static int PreparerFichiers()
    {
        var fabrique = FabriqueInstallation.CreerProduction(
            LimitesInstallation.DossierProgrammeParDefaut,
            MagasinVigie.RacineParDefaut);
        if (!fabrique.Elevation.EstEleve())
        {
            return 2;
        }

        try
        {
            fabrique.Service.Arreter();
        }
        catch (Exception)
        {
        }

        FermetureProgrammesVigie.DemanderFermeture();
        return 0;
    }
}
