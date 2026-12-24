namespace Vigie.App;

public enum ModeLancement
{
    Normal,
    Installer,
    Desinstaller,
    PreparerFichiers,
}

public sealed class ArgumentsLancement
{
    public ModeLancement Mode { get; init; }

    public bool Silencieux { get; init; }

    public bool Accepte { get; init; }

    public string? CodeCabinet { get; init; }

    public string? CodeProtection { get; init; }
}

/// <summary>
/// Lecture des arguments --installer, --desinstaller, /PROTECTION=, /CODE=.
/// Ne jamais journaliser la ligne de commande.
/// </summary>
public static class AnalyseurArguments
{
    /// <summary>
    /// Les commandes d’installation, de désinstallation et de préparation
    /// n’utilisent pas le mutex de la fenêtre principale.
    /// </summary>
    public static bool UtiliseMutexFenetre(ModeLancement mode) => mode == ModeLancement.Normal;

    public static ArgumentsLancement Lire(IReadOnlyList<string> args)
    {
        var mode = ModeLancement.Normal;
        var silencieux = false;
        var accepte = false;
        string? code = null;
        string? protection = null;

        foreach (var brut in args)
        {
            if (string.IsNullOrWhiteSpace(brut))
            {
                continue;
            }

            var arg = brut.Trim();
            if (Egal(arg, "--installer") || Egal(arg, "/INSTALLER"))
            {
                mode = ModeLancement.Installer;
                continue;
            }

            if (Egal(arg, "--desinstaller") || Egal(arg, "/DESINSTALLER"))
            {
                mode = ModeLancement.Desinstaller;
                continue;
            }

            if (Egal(arg, "--preparer-fichiers"))
            {
                mode = ModeLancement.PreparerFichiers;
                continue;
            }

            if (Egal(arg, "/SILENT") || Egal(arg, "/VERYSILENT") || Egal(arg, "--silent"))
            {
                silencieux = true;
                continue;
            }

            if (Egal(arg, "/ACCEPTE") || Egal(arg, "--accepte"))
            {
                accepte = true;
                continue;
            }

            if (EssayerValeur(arg, "/CODE=", out var c) || EssayerValeur(arg, "--code=", out c))
            {
                code = c;
                continue;
            }

            if (EssayerValeur(arg, "/PROTECTION=", out var p) || EssayerValeur(arg, "--protection=", out p))
            {
                protection = p;
            }
        }

        return new ArgumentsLancement
        {
            Mode = mode,
            Silencieux = silencieux,
            Accepte = accepte,
            CodeCabinet = code,
            CodeProtection = protection,
        };
    }

    private static bool Egal(string a, string b) =>
        string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static bool EssayerValeur(string arg, string prefixe, out string valeur)
    {
        if (arg.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase))
        {
            valeur = arg[prefixe.Length..];
            return true;
        }

        valeur = "";
        return false;
    }
}
