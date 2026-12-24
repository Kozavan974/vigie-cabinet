using Microsoft.Win32;

namespace Vigie.Service.Installation;

/// <summary>
/// Inscription de Vigie.Tray.exe dans la clé Run machine.
/// </summary>
public sealed class InscriptionIconeSessionWindows : IInscriptionIconeSession
{
    private const string CheminRun = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string NomTray = "Vigie.Tray.exe";

    public void Inscrire(string cheminTray)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cheminTray);
        using var machine = OuvrirMachine();
        using var cle = machine.CreateSubKey(CheminRun, writable: true)
            ?? throw new InvalidOperationException("Cle Run inaccessible.");
        cle.SetValue(LimitesInstallation.NomValeurRun, "\"" + cheminTray + "\"", RegistryValueKind.String);
    }

    public void Retirer()
    {
        using var machine = OuvrirMachine();
        using var cle = machine.OpenSubKey(CheminRun, writable: true);
        cle?.DeleteValue(LimitesInstallation.NomValeurRun, throwOnMissingValue: false);
    }

    public bool EstInscrite()
    {
        using var machine = OuvrirMachine();
        using var cle = machine.OpenSubKey(CheminRun, writable: false);
        var valeur = cle?.GetValue(LimitesInstallation.NomValeurRun) as string;
        return CheminTrayInscrit(valeur);
    }

    internal static bool CheminTrayInscrit(string? valeur)
    {
        if (string.IsNullOrWhiteSpace(valeur))
        {
            return false;
        }

        var texte = valeur.Trim();
        string chemin;
        if (texte.StartsWith('"'))
        {
            var fin = texte.IndexOf('"', 1);
            if (fin <= 1)
            {
                return false;
            }

            chemin = texte[1..fin].Trim();
        }
        else
        {
            chemin = texte;
        }

        if (string.IsNullOrWhiteSpace(chemin))
        {
            return false;
        }

        try
        {
            return string.Equals(Path.GetFileName(chemin), NomTray, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static RegistryKey OuvrirMachine() =>
        RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
}
