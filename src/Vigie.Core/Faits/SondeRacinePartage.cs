namespace Vigie.Core.Faits;

/// <summary>
/// Teste l’accès à la racine d’un dossier partagé sans lire ni garder aucun nom.
/// </summary>
public static class SondeRacinePartage
{
    public static readonly TimeSpan DelaiSonde = TimeSpan.FromSeconds(3);

    public static LectureRacinePartage Sonder(string? racine)
    {
        if (string.IsNullOrWhiteSpace(racine))
        {
            return new LectureRacinePartage { Vide = true };
        }

        try
        {
            using var e = Directory.EnumerateFileSystemEntries(racine).GetEnumerator();
            e.MoveNext();
            return new LectureRacinePartage { Ok = true };
        }
        catch (Exception ex)
        {
            return new LectureRacinePartage
            {
                Ok = false,
                CodeWindows = "0x" + ex.HResult.ToString("X8"),
            };
        }
    }

    public static LectureRacinePartage SonderBorne(string? racine, TimeSpan? delai = null)
    {
        if (string.IsNullOrWhiteSpace(racine))
        {
            return new LectureRacinePartage { Vide = true };
        }

        var limite = delai ?? DelaiSonde;
        var tache = Task.Run(() => Sonder(racine));
        if (!tache.Wait(limite))
        {
            return new LectureRacinePartage
            {
                Ok = false,
                CodeWindows = "0x800705B4",
            };
        }

        return tache.Result;
    }
}

public sealed class LectureRacinePartage
{
    public bool Vide { get; init; }

    public bool Ok { get; init; }

    public string? CodeWindows { get; init; }
}
