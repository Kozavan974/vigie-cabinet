using System.Xml.Linq;
using Vigie.Texts;

namespace Vigie.Checks.Tests;

public sealed class TextesAlmBannisTests
{
    private static readonly string[] Mots =
    [
        "appairage", "appairer", "appairé", "MySQL", "SMB", "PC/SC", "GALSS", "DLL", "NTP",
        "UAC", "TCP", "localhost", "VirtualStore", "registre", "invalide", "corrompu", "fatal",
        "critique", "échec", "échoué",
    ];

    [Fact]
    public void Cles_alm_hors_technique_sans_mots_bannis()
    {
        var resx = TrouverResx();
        var doc = XDocument.Load(resx);
        foreach (var data in doc.Root!.Elements("data"))
        {
            var nom = (string?)data.Attribute("name");
            if (nom is null || !nom.StartsWith("ALM-", StringComparison.Ordinal))
            {
                continue;
            }

            if (nom.EndsWith(".technique", StringComparison.Ordinal))
            {
                continue;
            }

            var texte = Textes.Lire(nom);
            foreach (var mot in Mots)
            {
                Assert.DoesNotContain(mot, texte, StringComparison.OrdinalIgnoreCase);
            }

            Assert.DoesNotContain(@"C:\", texte, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(@"\\", texte, StringComparison.Ordinal);
            Assert.DoesNotContain(".ini", texte, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(".exe", texte, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(".dll", texte, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("ALM-", texte, StringComparison.Ordinal);
            Assert.DoesNotContain("port", texte, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Fiches_alm_j23b_sans_mots_bannis()
    {
        var dossier = TrouverFiches();
        string[] codes = ["ALM-01", "ALM-02", "ALM-03", "ALM-04", "ALM-06", "ALM-07", "ALM-11"];
        foreach (var code in codes)
        {
            var chemin = Path.Combine(dossier, code + ".md");
            Assert.True(File.Exists(chemin), chemin);
            var octets = File.ReadAllBytes(chemin);
            Assert.False(octets.Length >= 3 && octets[0] == 0xEF && octets[1] == 0xBB && octets[2] == 0xBF);
            var texte = File.ReadAllText(chemin);
            Assert.Contains("## Que faire ?", texte, StringComparison.Ordinal);
            Assert.Contains(
                "Vous n'y arrivez pas ? Créez un rapport et envoyez-le à votre maintenance.",
                texte,
                StringComparison.Ordinal);
            Assert.Contains("votre maintenance", texte, StringComparison.OrdinalIgnoreCase);
            Assert.False(
                MelangeInterlocuteurs(texte),
                code + " mélange deux interlocuteurs.");
            var horsLiens = RetirerLiens(texte);
            foreach (var mot in Mots)
            {
                Assert.DoesNotContain(mot, horsLiens, StringComparison.OrdinalIgnoreCase);
            }

            Assert.DoesNotContain(@"C:\", horsLiens, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(".ini", horsLiens, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(".exe", horsLiens, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(".dll", horsLiens, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("enregistrer", horsLiens, StringComparison.OrdinalIgnoreCase);
        }

        Assert.False(File.Exists(Path.Combine(dossier, "ALM-08.md")));
        Assert.False(File.Exists(Path.Combine(dossier, "ALM-09.md")));
        Assert.False(File.Exists(Path.Combine(dossier, "ALM-10.md")));
    }

    private static bool MelangeInterlocuteurs(string texte)
    {
        var maintenance = texte.Contains("maintenance", StringComparison.OrdinalIgnoreCase);
        var assistance = texte.Contains("assistance AlmaPro", StringComparison.OrdinalIgnoreCase);
        var bcb = texte.Contains("Claude Bernard", StringComparison.OrdinalIgnoreCase);
        var n = 0;
        if (maintenance)
        {
            n++;
        }

        if (assistance)
        {
            n++;
        }

        if (bcb)
        {
            n++;
        }

        return n > 1;
    }

    private static string RetirerLiens(string texte)
    {
        var lignes = texte.Split('\n');
        return string.Join('\n', lignes.Where(l => !l.Contains("http", StringComparison.OrdinalIgnoreCase)));
    }

    private static string TrouverResx()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidat = Path.Combine(dir.FullName, "src", "Vigie.Texts", "Textes.resx");
            if (File.Exists(candidat))
            {
                return candidat;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Textes.resx");
    }

    private static string TrouverFiches()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidat = Path.Combine(dir.FullName, "docs", "que-faire");
            if (Directory.Exists(candidat))
            {
                return candidat;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("docs/que-faire");
    }
}
