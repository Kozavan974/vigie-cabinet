using Vigie.Texts;

namespace Vigie.Service.Tests.Canal;

public sealed class TextesIconeTests
{
    [Fact]
    public void Cles_de_l_icone_existent()
    {
        Assert.Equal("Ouvrir Vigie", Textes.Lire("icone.menu.ouvrir"));
        Assert.Equal("Vérifier ce poste", Textes.Lire("icone.menu.verifier"));
        Assert.Equal("Vigie ne surveille plus ce poste", Textes.Lire("icone.service_absent"));
        Assert.Equal("Tout fonctionne normalement sur ce poste.", Textes.Lire("accueil.tout_va_bien"));
    }
}
