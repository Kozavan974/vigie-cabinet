using Vigie.App.Presentation;
using Vigie.App.Services;
using Vigie.Texts;

namespace Vigie.App.Tests.Presentation;

public sealed class FenetrePrincipaleVueModeleTests
{
    [Fact]
    public void Service_absent_affiche_le_message_sans_exception()
    {
        var modele = new FenetrePrincipaleVueModele(new LecteurFactice(new EtatLocalLu
        {
            ServiceJoignable = false,
        }));

        Assert.True(modele.ServiceAbsent);
        Assert.Equal(Textes.Lire("fenetre.service_absent"), modele.MessageServiceAbsent);
        Assert.Empty(modele.Postes.Lignes);
    }

    [Fact]
    public void Poste_unique_affiche_le_message_seul()
    {
        var modele = new FenetrePrincipaleVueModele(new LecteurFactice(new EtatLocalLu
        {
            ServiceJoignable = true,
            NomPoste = "Cabinet",
            NomCabinet = "",
            Role = "posteUnique",
            Postes =
            [
                new PosteLu { NomPoste = "Cabinet", Etat = "allume", SessionOuverte = true },
            ],
        }));

        Assert.True(modele.Postes.AfficherMessageSeul);
        Assert.Equal(Textes.Lire("postes.seul"), modele.Postes.MessageSeul);
        Assert.Empty(modele.Postes.Lignes);
    }

    [Fact]
    public void Poste_acces_distant_affiche_le_message_seul()
    {
        var modele = new FenetrePrincipaleVueModele(new LecteurFactice(new EtatLocalLu
        {
            ServiceJoignable = true,
            Role = "posteAccesDistant",
        }));

        Assert.True(modele.Postes.AfficherMessageSeul);
        Assert.Equal(Textes.Lire("postes.seul"), modele.Postes.MessageSeul);
    }

    [Fact]
    public void Postes_du_cabinet_listent_les_lignes()
    {
        var modele = new FenetrePrincipaleVueModele(new LecteurFactice(new EtatLocalLu
        {
            ServiceJoignable = true,
            NomPoste = "Accueil",
            NomCabinet = "Cabinet des Lilas",
            Role = "posteCabinet",
            Postes =
            [
                new PosteLu
                {
                    NomPoste = "Accueil",
                    Etat = "allume",
                    SessionOuverte = true,
                    DernierContact = "2026-12-04T16:42:07+04:00",
                },
                new PosteLu
                {
                    NomPoste = "Bureau",
                    Etat = "veille",
                    SessionOuverte = false,
                },
            ],
        }));

        Assert.False(modele.Postes.AfficherMessageSeul);
        Assert.Equal(2, modele.Postes.Lignes.Count);
        Assert.Equal(CategorieVisuelle.Veille, modele.Postes.Lignes[1].Categorie);
        Assert.Contains("Cabinet des Lilas", modele.TitreFenetre, StringComparison.Ordinal);
        Assert.Contains("Accueil", modele.TitreFenetre, StringComparison.Ordinal);
    }

    [Fact]
    public void Toutes_les_cles_texts_utilisees_existent()
    {
        foreach (var cle in FenetrePrincipaleVueModele.ClesTextsUtilisees)
        {
            var texte = Textes.Lire(cle);
            Assert.False(string.IsNullOrWhiteSpace(texte), cle);
        }
    }

    private sealed class LecteurFactice(EtatLocalLu etat) : ILecteurEtatLocal
    {
        public EtatLocalLu Lire() => etat;
    }
}
