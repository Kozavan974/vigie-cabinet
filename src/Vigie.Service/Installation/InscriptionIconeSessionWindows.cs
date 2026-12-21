using Microsoft.Win32;

namespace Vigie.Service.Installation;

/// <summary>
/// Inscription de Vigie.Tray.exe dans la clé Run machine.
/// </summary>
public sealed class InscriptionIconeSessionWindows : IInscriptionIconeSession
{
    private const string CheminRun = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";

    public void Inscrire(string cheminTray)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cheminTray);
        using var cle = Registry.LocalMachine.CreateSubKey(CheminRun, writable: true)
            ?? throw new InvalidOperationException("Cle Run inaccessible.");
        cle.SetValue(LimitesInstallation.NomValeurRun, "\"" + cheminTray + "\"", RegistryValueKind.String);
    }

    public void Retirer()
    {
        using var cle = Registry.LocalMachine.OpenSubKey(CheminRun, writable: true);
        cle?.DeleteValue(LimitesInstallation.NomValeurRun, throwOnMissingValue: false);
    }

    public bool EstInscrite()
    {
        using var cle = Registry.LocalMachine.OpenSubKey(CheminRun, writable: false);
        var valeur = cle?.GetValue(LimitesInstallation.NomValeurRun) as string;
        return !string.IsNullOrWhiteSpace(valeur)
            && valeur.Contains("Vigie.Tray.exe", StringComparison.OrdinalIgnoreCase);
    }
}
