using System.Text.RegularExpressions;
using Vigie.App.Presentation;

namespace Vigie.App.Tests.Presentation;

public sealed class FormatageTitreFenetreTests
{
    private static readonly Regex MotifCodeCabinet = new(
        @"^[A-HJ-NP-Z]{2}-\d{4}$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    [Fact]
    public void Titre_avec_cabinet_et_poste()
    {
        var titre = FormatageTitreFenetre.Formater("Cabinet des Lilas", "Accueil");

        Assert.Contains("Cabinet des Lilas", titre, StringComparison.Ordinal);
        Assert.Contains("Accueil", titre, StringComparison.Ordinal);
        Assert.DoesNotContain("KQ-4821", titre, StringComparison.Ordinal);
    }

    [Fact]
    public void Titre_sans_cabinet_n_affiche_que_le_poste()
    {
        var titre = FormatageTitreFenetre.Formater("", "Secrétariat");

        Assert.Equal("Secrétariat", titre);
    }

    [Fact]
    public void Titre_ne_contient_jamais_un_code_cabinet()
    {
        var titre = FormatageTitreFenetre.Formater("Cabinet des Lilas", "Accueil");
        var parties = titre.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        Assert.DoesNotContain(parties, partie => MotifCodeCabinet.IsMatch(partie));
    }
}
