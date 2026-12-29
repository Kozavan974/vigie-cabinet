using System.Windows;
using Vigie.App.Installation;
using Vigie.Core;
using Vigie.Core.Stockage;
using Vigie.Service.Installation;

namespace Vigie.App;

public partial class App : Application
{
    private GardeInstance? _gardeFenetre;
    private EventWaitHandle? _signalFenetre;
    private ManualResetEvent? _arretSignal;
    private Thread? _filSignal;
    private MainWindow? _fenetrePrincipale;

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
                if (!PrendreInstanceFenetre())
                {
                    Shutdown();
                    return;
                }

                _fenetrePrincipale = new MainWindow();
                _fenetrePrincipale.Show();
                DemarrerAttenteSignal();
                break;
        }

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        ArreterAttenteSignal();
        _gardeFenetre?.Dispose();
        _gardeFenetre = null;
        base.OnExit(e);
    }

    private bool PrendreInstanceFenetre()
    {
        var issue = GardeInstance.Essayer(GardeInstance.NomFenetre, out _gardeFenetre);
        if (issue == IssueGardeInstance.Acquise)
        {
            return true;
        }

        GardeInstance.Signaler(GardeInstance.NomSignalFenetre);
        return false;
    }

    private void DemarrerAttenteSignal()
    {
        _signalFenetre = GardeInstance.CreerSignal(GardeInstance.NomSignalFenetre);
        if (_signalFenetre is null)
        {
            return;
        }

        _arretSignal = new ManualResetEvent(false);
        var signal = _signalFenetre;
        var arret = _arretSignal;
        _filSignal = new Thread(() => AttendreSignal(signal, arret))
        {
            IsBackground = true,
            Name = "Vigie.App.RamenerFenetre",
        };
        _filSignal.Start();
    }

    private void AttendreSignal(EventWaitHandle signal, ManualResetEvent arret)
    {
        var attentes = new WaitHandle[] { signal, arret };
        while (true)
        {
            int index;
            try
            {
                index = WaitHandle.WaitAny(attentes);
            }
            catch (AbandonedMutexException)
            {
                continue;
            }
            catch (ObjectDisposedException)
            {
                return;
            }

            if (index != 0)
            {
                return;
            }

            try
            {
                Dispatcher.Invoke(RamenerFenetre);
            }
            catch (Exception)
            {
            }
        }
    }

    private void RamenerFenetre()
    {
        var fenetre = _fenetrePrincipale ?? Current.Windows.OfType<MainWindow>().FirstOrDefault();
        if (fenetre is null)
        {
            return;
        }

        if (fenetre.WindowState == WindowState.Minimized)
        {
            fenetre.WindowState = WindowState.Normal;
        }

        fenetre.Show();
        fenetre.Activate();
        fenetre.Topmost = true;
        fenetre.Topmost = false;
        fenetre.Focus();
    }

    private void ArreterAttenteSignal()
    {
        try
        {
            _arretSignal?.Set();
        }
        catch (ObjectDisposedException)
        {
        }

        if (_filSignal is { IsAlive: true })
        {
            _filSignal.Join(TimeSpan.FromSeconds(2));
        }

        _filSignal = null;
        _signalFenetre?.Dispose();
        _signalFenetre = null;
        _arretSignal?.Dispose();
        _arretSignal = null;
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

        // Second passage silencieux : ne pas ouvrir le magasin, cela recréerait
        // ProgramData\Vigie avant EstDejaRetire.
        if (arguments.Silencieux
            && EntreeDesinstallation.DejaRetireSansOuvrir(MagasinVigie.RacineParDefaut, fabrique.Service))
        {
            return 0;
        }

        var modele = FenetreDesinstallationVueModele.CreerProduction(fabrique, arguments);
        if (arguments.Silencieux)
        {
            if (modele.Executer())
            {
                return 0;
            }

            // 1 = annulation volontaire ; un échec silencieux ne doit pas s'y confondre.
            return modele.CodeSortie is 0 or 1 ? 3 : modele.CodeSortie;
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
