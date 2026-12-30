namespace Vigie.Core.Almapro;

/// <summary>
/// Refuse l’ouverture des dossiers et fichiers interdits, après normalisation.
/// </summary>
public sealed class GardeCheminsAlmaPro
{
    private static readonly HashSet<string> SegmentsInterdits = new(StringComparer.OrdinalIgnoreCase)
    {
        "TraceDMP",
        "TransactionJS",
        "imageexterne",
        "exportalma",
        "DUMP",
    };

    private static readonly HashSet<string> FichiersInterdits = new(StringComparer.OrdinalIgnoreCase)
    {
        "paramalma.ini",
        "ClearMed.ini",
        "majalmarecente.ini",
        "Sauvegarde autonome AlmaPro MySQL.wx",
        "Licence.exe",
        "pbcb.inf",
        "inca.xml",
        "FileZilla Server.xml",
    };

    private readonly object _verrou = new();
    private readonly List<string> _dossiersDynamiques = [];

    public void AjouterDossierInterdit(string? chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin))
        {
            return;
        }

        var normalise = Normaliser(chemin);
        if (normalise is null)
        {
            return;
        }

        lock (_verrou)
        {
            foreach (var existant in _dossiersDynamiques)
            {
                if (string.Equals(existant, normalise, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            _dossiersDynamiques.Add(normalise);
        }
    }

    public MotifLecture? Evaluer(string chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin))
        {
            return MotifLecture.ErreurLecture;
        }

        var normalise = Normaliser(chemin);
        if (normalise is null)
        {
            return MotifLecture.ErreurLecture;
        }

        if (EstFichierInterdit(normalise) || EstDossierOuFichierInterdit(normalise))
        {
            return MotifLecture.CheminInterdit;
        }

        return null;
    }

    public string? Normaliser(string chemin)
    {
        try
        {
            var prepare = chemin.Trim().Trim('"').Replace('/', '\\');
            if (prepare.Length == 0)
            {
                return null;
            }

            return Path.GetFullPath(prepare);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public string? ResoudreRelatif(string dossierBase, string? relatif)
    {
        if (string.IsNullOrWhiteSpace(relatif) || string.IsNullOrWhiteSpace(dossierBase))
        {
            return null;
        }

        try
        {
            var prepare = relatif.Trim().Trim('"').Replace('/', '\\');
            if (Path.IsPathRooted(prepare))
            {
                return Normaliser(prepare);
            }

            return Normaliser(Path.Combine(dossierBase, prepare));
        }
        catch (Exception)
        {
            return null;
        }
    }

    private bool EstDossierOuFichierInterdit(string normalise)
    {
        lock (_verrou)
        {
            foreach (var dossier in _dossiersDynamiques)
            {
                if (EstSousOuEgal(normalise, dossier))
                {
                    return true;
                }
            }
        }

        var racine = Path.GetPathRoot(normalise) ?? "";
        var reste = normalise[racine.Length..];
        var segments = reste.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var sousSauvegardeAutonome = false;
        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];
            if (segment.Length == 0)
            {
                continue;
            }

            if (SegmentsInterdits.Contains(segment))
            {
                return true;
            }

            if (segment.Equals("svgalmapromysql-physique", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (EstArchive(segment))
            {
                return true;
            }

            if (segment.Equals("Sauvegarde autonome AlmaPro MySQL", StringComparison.OrdinalIgnoreCase))
            {
                sousSauvegardeAutonome = true;
                continue;
            }

            if (sousSauvegardeAutonome && segment.Equals("Sauvegarde", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (segment.Equals("FileZilla Server", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool EstFichierInterdit(string normalise)
    {
        var nom = Path.GetFileName(normalise);
        if (FichiersInterdits.Contains(nom))
        {
            return true;
        }

        var dossier = Path.GetFileName(Path.GetDirectoryName(normalise) ?? "");
        if (nom.Equals("Almapro2018.ini", StringComparison.OrdinalIgnoreCase)
            && dossier.Equals("AlmaPro2018", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (dossier.Equals("BCBUpdate", StringComparison.OrdinalIgnoreCase) && EstJournalBcbUpdate(nom))
        {
            return true;
        }

        if (nom.EndsWith(".log", StringComparison.OrdinalIgnoreCase)
            && nom.Contains("FileZilla", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private static bool EstJournalBcbUpdate(string nom)
    {
        if (nom.Length != 12 || !nom.EndsWith(".log", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        for (var i = 0; i < 8; i++)
        {
            if (!char.IsDigit(nom[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool EstArchive(string segment)
    {
        if (segment.Length != 8 || !segment.StartsWith("ARCHIVE", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return segment[7] is >= '1' and <= '7';
    }

    internal static bool EstSousOuEgal(string chemin, string dossier)
    {
        if (string.Equals(chemin, dossier, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var prefixe = dossier.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        return chemin.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase);
    }
}
