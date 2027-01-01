using System.Xml.Linq;
using Vigie.Texts;

namespace Vigie.Checks.Tests;

public sealed class TextesSavBannisTests
{
    private static readonly string[] Mots =
    [
        "appairage", "appairer", "appairé", "MySQL", "SMB", "PC/SC", "GALSS", "DLL", "NTP",
        "UAC", "TCP", "localhost", "VirtualStore", "registre", "invalide", "corrompu", "fatal",
        "critique", "échec", "échoué",
    ];

    [Fact]
    public void Cles_sav_hors_technique_sans_mots_bannis()
    {
        var resx = TrouverResx();
        var doc = XDocument.Load(resx);
        foreach (var data in doc.Root!.Elements("data"))
        {
            var nom = (string?)data.Attribute("name");
            if (nom is null || !nom.StartsWith("SAV-", StringComparison.Ordinal))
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
            Assert.DoesNotContain("SAV-", texte, StringComparison.Ordinal);
        }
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
}
