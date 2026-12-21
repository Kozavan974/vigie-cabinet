using Vigie.App.Presentation;
using Vigie.Texts;

namespace Vigie.App.Tests.Presentation;

public sealed class CorrespondanceEtatPresenceTests
{
    [Theory]
    [InlineData("allume", "presence.allume", CategorieVisuelle.EnOrdre)]
    [InlineData("veille", "presence.veille", CategorieVisuelle.Veille)]
    [InlineData("eteint", "presence.eteint", CategorieVisuelle.Eteint)]
    [InlineData("injoignable", "presence.injoignable", CategorieVisuelle.Probleme)]
    public void Etat_canal_vers_libelle_et_categorie(string etat, string cle, CategorieVisuelle categorie)
    {
        var (libelle, obtenue) = CorrespondanceEtatPresence.Pour(etat);

        Assert.Equal(Textes.Lire(cle), libelle);
        Assert.Equal(categorie, obtenue);
    }

    [Fact]
    public void En_veille_n_utilise_jamais_a_surveiller()
    {
        var (_, categorie) = CorrespondanceEtatPresence.Pour("veille");

        Assert.Equal(CategorieVisuelle.Veille, categorie);
        Assert.NotEqual(CategorieVisuelle.ASurveiller, categorie);
    }
}
