using System.Security.Principal;

namespace Vigie.Core.Stockage;

internal sealed class CheminsStockage
{
    public CheminsStockage(string racine)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(racine);
        Racine = Path.GetFullPath(racine);
        Etat = Path.Combine(Racine, "etat.json");
        Historique = Path.Combine(Racine, "historique");
        Resultats = Path.Combine(Racine, "resultats");
        Copies = Path.Combine(Racine, "copies");
        Journaux = Path.Combine(Racine, "journaux");
        Secrets = Path.Combine(Racine, "secrets");
        Autorite = Path.Combine(Racine, "autorite");
        Registre = Path.Combine(Racine, "rapports-registre.json");
    }

    public string Racine { get; }

    public string Etat { get; }

    public string Historique { get; }

    public string Resultats { get; }

    public string Copies { get; }

    public string Journaux { get; }

    public string Secrets { get; }

    public string Autorite { get; }

    public string Registre { get; }

    public static string RacineParDefaut { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "Vigie");

    public void CreerArborescence()
    {
        Directory.CreateDirectory(Racine);
        Directory.CreateDirectory(Historique);
        Directory.CreateDirectory(Resultats);
        Directory.CreateDirectory(Copies);
        Directory.CreateDirectory(Journaux);
        CreerDossierSiAccessible(Secrets);
        Directory.CreateDirectory(Autorite);
    }

    internal static void CreerDossierSiAccessible(string dossier)
    {
        try
        {
            Directory.CreateDirectory(dossier);
        }
        catch (UnauthorizedAccessException) when (PeutIgnorerAccesSecrets())
        {
            // Assistant Admin : secrets déjà réservé au système.
        }
    }

    private static bool PeutIgnorerAccesSecrets()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        using var identite = WindowsIdentity.GetCurrent();
        return !identite.IsSystem;
    }

    public string ResultatsDuPoste(string nomPoste)
    {
        if (!NomDossierResultatValide(nomPoste))
        {
            throw new ArgumentException("Nom de poste invalide.", nameof(nomPoste));
        }

        return Path.Combine(Resultats, nomPoste.Trim());
    }

    public static bool NomDossierResultatValide(string? nomPoste)
    {
        if (string.IsNullOrWhiteSpace(nomPoste))
        {
            return false;
        }

        var nom = nomPoste.Trim();
        if (nom is "." or ".." ||
            nom.Contains("..", StringComparison.Ordinal) ||
            nom.Contains('/') ||
            nom.Contains('\\') ||
            nom.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return false;
        }

        return string.Equals(Path.GetFileName(nom), nom, StringComparison.Ordinal);
    }

    public static string AssainirNom(string nom)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nom);
        var caracteres = nom.Trim().ToCharArray();
        for (var i = 0; i < caracteres.Length; i++)
        {
            var c = caracteres[i];
            if (c is '\\' or '/' or ':' or '*' or '?' or '"' or '<' or '>' or '|')
            {
                caracteres[i] = '_';
            }
        }

        var propre = new string(caracteres);
        if (propre is "." or "..")
        {
            throw new ArgumentException("Nom de dossier invalide.", nameof(nom));
        }

        return propre;
    }

    public static bool EstRegistre(string chemin)
    {
        var nom = Path.GetFileName(chemin);
        return nom.StartsWith("rapports-registre.json", StringComparison.OrdinalIgnoreCase);
    }
}
