using Vigie.App.Presentation;
using Vigie.App.Services;
using Vigie.Core;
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
            ServeurJoignable = true,
            NomPoste = "Accueil",
            NomCabinet = "Cabinet des Lilas",
            Role = "posteCabinet",
            Postes =
            [
                new PosteLu
                {
                    NomPoste = "Accueil",
                    Role = "posteCabinet",
                    Etat = "allume",
                    SessionOuverte = true,
                    DernierContact = "2026-12-04T16:42:07+04:00",
                },
                new PosteLu
                {
                    NomPoste = "Bureau",
                    Role = "posteCabinet",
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
    public void Poste_a_distance_affiche_la_mention_tailscale()
    {
        var modele = new FenetrePrincipaleVueModele(new LecteurFactice(new EtatLocalLu
        {
            ServiceJoignable = true,
            ServeurJoignable = true,
            Role = "posteCabinet",
            Postes =
            [
                new PosteLu
                {
                    NomPoste = "Domicile",
                    Role = "posteADistance",
                    Etat = "allume",
                    SessionOuverte = true,
                },
            ],
        }));

        Assert.Single(modele.Postes.Lignes);
        Assert.Contains(Textes.Lire("postes.mention.distance"), modele.Postes.Lignes[0].NomPoste, StringComparison.Ordinal);
        Assert.Equal(Textes.Lire("bouton.distant_allumer_sur_place"), modele.Postes.Lignes[0].LibelleReveiller);
        Assert.False(modele.Postes.Lignes[0].PeutReveiller);
    }

    [Fact]
    public void Serveur_injoignable_affiche_le_bandeau()
    {
        var modele = new FenetrePrincipaleVueModele(new LecteurFactice(new EtatLocalLu
        {
            ServiceJoignable = true,
            ServeurJoignable = false,
            Role = "posteCabinet",
            NomPoste = "Accueil",
        }));

        Assert.True(modele.ServeurInjoignable);
        Assert.Equal(Textes.Lire("postes.serveur_ne_repond_pas"), modele.MessageServeurInjoignable);
        Assert.False(modele.ServiceAbsent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_propos_affiche_la_version_sans_jargon(bool estVersionDeTest)
    {
        var identite = new IdentiteEssai("0.2.0-essai", estVersionDeTest);
        var modele = new FenetrePrincipaleVueModele(
            new LecteurFactice(new EtatLocalLu { ServiceJoignable = true, NomPoste = "Cabinet" }),
            identite);

        Assert.Contains("Version 0.2.0-essai", modele.APropos.Message, StringComparison.Ordinal);
        Assert.Contains(Textes.Lire("a_propos.editeur"), modele.APropos.Message, StringComparison.Ordinal);
        Assert.Contains(Textes.Lire("commun.avertissement"), modele.APropos.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("0.1.0", modele.APropos.Message, StringComparison.Ordinal);
        if (estVersionDeTest)
        {
            Assert.Contains(Textes.Lire("verif.version_test"), modele.APropos.Message, StringComparison.Ordinal);
        }
        else
        {
            Assert.DoesNotContain(Textes.Lire("verif.version_test"), modele.APropos.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Rubrique_postes_relit_la_liste_du_serveur()
    {
        var lecteur = new LecteurFactice(new EtatLocalLu
        {
            ServiceJoignable = true,
            ServeurJoignable = true,
            NomPoste = "Serveur",
            Role = "serveur",
            Postes =
            [
                new PosteLu { NomPoste = "Serveur", Role = "serveur", Etat = "allume", SessionOuverte = true },
            ],
        });
        var modele = new FenetrePrincipaleVueModele(lecteur);
        Assert.Single(modele.Postes.Lignes);

        lecteur.Etat = new EtatLocalLu
        {
            ServiceJoignable = true,
            ServeurJoignable = true,
            NomPoste = "Serveur",
            Role = "serveur",
            Postes =
            [
                new PosteLu { NomPoste = "Serveur", Role = "serveur", Etat = "allume", SessionOuverte = true },
                new PosteLu { NomPoste = "Laurent", Role = "posteCabinet", Etat = "allume", SessionOuverte = true },
            ],
        };
        modele.Selectionner(RubriqueId.Postes);

        Assert.Equal(2, modele.Postes.Lignes.Count);
        Assert.Contains(modele.Postes.Lignes, l => l.NomPoste == "Laurent");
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
        public EtatLocalLu Etat { get; set; } = etat;

        public EtatLocalLu Lire() => Etat;
    }

    private sealed class IdentiteEssai(string version, bool estVersionDeTest) : IIdentiteFabricationVigie
    {
        public string Version { get; } = version;

        public bool EstVersionDeTest { get; } = estVersionDeTest;
    }
}
