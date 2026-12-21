using System.Net;
using Vigie.Core.Almapro;
using Vigie.Core.Role;
using Vigie.Core.Tests.Almapro;

namespace Vigie.Core.Tests.Role;

public sealed class DetecteurRoleTests
{
    [Fact]
    public void Base_ici_et_vigie_present_demande()
    {
        var lecture = LireServeur();
        var resultat = Detecter(lecture, partage: true, CheminServeurVigie.Lan);
        Assert.True(resultat.DemandeExplicite);
        Assert.Equal(1, resultat.Etape);
    }

    [Fact]
    public void Base_ici_partage_serveur()
    {
        var lecture = LireServeur();
        var resultat = Detecter(lecture, partage: true, CheminServeurVigie.Injoignable);
        Assert.Equal("serveur", resultat.Role);
        Assert.Equal(2, resultat.Etape);
    }

    [Fact]
    public void Base_ici_sans_partage_poste_unique()
    {
        var lecture = Lire("synthetiques", "MedicalProject-poste-unique.ini");
        var resultat = Detecter(lecture, partage: false, CheminServeurVigie.Injoignable);
        Assert.Equal("posteUnique", resultat.Role);
        Assert.Equal(3, resultat.Etape);
    }

    [Fact]
    public void Chemin_lan_poste_cabinet_meme_si_servername_tailscale()
    {
        var lecture = Lire("reel-4.4.1.3", "MedicalProject.ini");
        var resultat = Detecter(lecture, partage: false, CheminServeurVigie.Lan);
        Assert.Equal("posteCabinet", resultat.Role);
        Assert.Equal(4, resultat.Etape);
    }

    [Fact]
    public void Chemin_tailscale_poste_a_distance()
    {
        var lecture = Lire("synthetiques", "MedicalProject-cabinet-lan.ini");
        var resultat = Detecter(lecture, partage: false, CheminServeurVigie.Tailscale);
        Assert.Equal("posteADistance", resultat.Role);
        Assert.Equal(4, resultat.Etape);
    }

    [Fact]
    public void Adresse_publique_sans_vigie_acces_distant()
    {
        var lecture = Lire("synthetiques", "MedicalProject-adresse-publique.ini");
        var resultat = Detecter(lecture, partage: false, CheminServeurVigie.Injoignable);
        Assert.Equal("posteAccesDistant", resultat.Role);
        Assert.Equal(5, resultat.Etape);
    }

    [Fact]
    public void Fichier_absent_demande()
    {
        var resultat = Detecter(LectureMedicalProject.Absent(), partage: false, CheminServeurVigie.Injoignable);
        Assert.True(resultat.DemandeExplicite);
        Assert.Equal(6, resultat.Etape);
    }

    [Fact]
    public void Lan_sans_vigie_demande()
    {
        var lecture = Lire("synthetiques", "MedicalProject-cabinet-lan.ini");
        var resultat = Detecter(lecture, partage: false, CheminServeurVigie.Injoignable);
        Assert.True(resultat.DemandeExplicite);
        Assert.Equal(6, resultat.Etape);
    }

    private static ResultatDetectionRole Detecter(
        LectureMedicalProject lecture,
        bool partage,
        CheminServeurVigie chemin) =>
        new DetecteurRole(new SondeServeurFixe(chemin), new SondePartageFixe(partage)).Detecter(lecture);

    private static LectureMedicalProject LireServeur() =>
        Lire("reel-serveur-4.4.0.9", "MedicalProject.ini");

    private static LectureMedicalProject Lire(params string[] parties)
    {
        var chemin = Path.Combine([LecteurMedicalProjectTests.RacineFixtures(), .. parties]);
        return new LecteurMedicalProject(new ResolveurVide(), () => [IPAddress.Parse("10.0.0.2")], () => "SERVEUR")
            .LireFichier(chemin);
    }

    private sealed class SondeServeurFixe : ISondeServeurVigie
    {
        private readonly CheminServeurVigie _chemin;

        public SondeServeurFixe(CheminServeurVigie chemin) => _chemin = chemin;

        public CheminServeurVigie Sonder() => _chemin;
    }

    private sealed class SondePartageFixe : ISondePartageAlmapro
    {
        private readonly bool _partage;

        public SondePartageFixe(bool partage) => _partage = partage;

        public bool DossierAlmaproPartage() => _partage;
    }

    private sealed class ResolveurVide : IResolveurNom
    {
        public IReadOnlyList<IPAddress> Resoudre(string nom, TimeSpan delai) => [];
    }
}
