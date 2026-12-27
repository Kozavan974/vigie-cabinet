using System.Text;
using System.Text.Json;

namespace Vigie.Core.Stockage;

internal static class EcritureSure
{
    public const string SuffixeTemporaire = ".vigie-tmp";
    public const string SuffixeSauvegarde = ".bak";
    public const string SuffixeIllisible = ".illisible";

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static void SupprimerTemporaires(string racine)
    {
        if (!Directory.Exists(racine))
        {
            return;
        }

        foreach (var fichier in Directory.EnumerateFiles(
                     racine,
                     "*" + SuffixeTemporaire,
                     EnumerationDossierVigie.Options))
        {
            try
            {
                File.Delete(fichier);
            }
            catch (Exception)
            {
                // Un temporaire encore verrouillé sera retenté au prochain démarrage.
            }
        }
    }

    public static bool EcrireAtomique(string chemin, ReadOnlySpan<byte> contenu, JournalTechnique journal)
    {
        var dossier = Path.GetDirectoryName(chemin);
        if (string.IsNullOrEmpty(dossier))
        {
            journal.Noter("Ecriture refusee : dossier manquant.");
            return false;
        }

        Directory.CreateDirectory(dossier);
        var temporaire = chemin + SuffixeTemporaire;
        try
        {
            using (var flux = new FileStream(temporaire, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                flux.Write(contenu);
                flux.Flush(flushToDisk: true);
            }

            if (File.Exists(chemin))
            {
                File.Replace(temporaire, chemin, chemin + SuffixeSauvegarde);
            }
            else
            {
                File.Move(temporaire, chemin);
            }

            return true;
        }
        catch (Exception)
        {
            journal.Noter("Ecriture impossible pour " + Path.GetFileName(chemin) + ".");
            try
            {
                if (File.Exists(temporaire))
                {
                    File.Delete(temporaire);
                }
            }
            catch (Exception)
            {
            }

            return false;
        }
    }

    public static bool EcrireTexteAtomique(string chemin, string texte, JournalTechnique journal) =>
        EcrireAtomique(chemin, Utf8.GetBytes(texte), journal);

    public static byte[]? LireOctets(string chemin, long tailleMax, out bool tropGrand)
    {
        tropGrand = false;
        if (!File.Exists(chemin))
        {
            return null;
        }

        using var flux = new FileStream(
            chemin,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        if (flux.Length > tailleMax)
        {
            tropGrand = true;
            return null;
        }

        var tampon = new byte[flux.Length];
        var lus = 0;
        while (lus < tampon.Length)
        {
            var n = flux.Read(tampon, lus, tampon.Length - lus);
            if (n == 0)
            {
                break;
            }

            lus += n;
        }

        if (lus != tampon.Length)
        {
            Array.Resize(ref tampon, lus);
        }

        return tampon;
    }

    public static string? LireTexte(string chemin, long tailleMax, out bool tropGrand)
    {
        var octets = LireOctets(chemin, tailleMax, out tropGrand);
        if (octets is null)
        {
            return null;
        }

        try
        {
            return Utf8.GetString(octets);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    public static void MettreDeCote(string chemin, JournalTechnique journal)
    {
        if (!File.Exists(chemin))
        {
            return;
        }

        var cible = chemin + SuffixeIllisible;
        if (File.Exists(cible))
        {
            cible = chemin + SuffixeIllisible + "-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        }

        try
        {
            File.Move(chemin, cible);
            journal.Noter("Fichier illisible mis de cote : " + Path.GetFileName(chemin) + ".");
        }
        catch (Exception)
        {
            journal.Noter("Impossible de mettre de cote " + Path.GetFileName(chemin) + ".");
        }
    }

    public static bool JsonLisible(string texte)
    {
        try
        {
            using var document = JsonDocument.Parse(texte);
            return document.RootElement.ValueKind is JsonValueKind.Object or JsonValueKind.Array;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
