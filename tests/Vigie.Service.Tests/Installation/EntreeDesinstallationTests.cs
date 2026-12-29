using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Vigie.Service.Installation;
using Vigie.Service.Reseau;

namespace Vigie.Service.Tests.Installation;

public sealed class EntreeDesinstallationTests
{
    [Fact]
    public void Second_passage_silencieux_ne_recree_pas_le_dossier_de_donnees()
    {
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-des-entree-" + Guid.NewGuid().ToString("N"));
        Assert.False(Directory.Exists(racine));

        var service = new ServiceMemoire();
        Assert.True(EntreeDesinstallation.DejaRetireSansOuvrir(racine, service));
        Assert.False(Directory.Exists(racine));
        Assert.False(Directory.Exists(Path.Combine(racine, "journaux")));

        // Ouvrir le magasin recréerait l'arborescence : le second passage ne doit pas le faire.
        Assert.False(File.Exists(Path.Combine(racine, "etat.json")));

        var programme = Path.Combine(Path.GetTempPath(), "Vigie-des-fab-" + Guid.NewGuid().ToString("N"));
        var fabrique = FabriqueInstallation.CreerProduction(programme, racine);
        fabrique.Acl.RouvrirSecrets(Path.Combine(racine, "secrets"));
        _ = fabrique.MisDeCote.ADesFichiers();
        Assert.True(EntreeDesinstallation.DejaRetireSansOuvrir(racine, service));
        Assert.False(Directory.Exists(racine));
        Assert.False(Directory.Exists(Path.Combine(racine, "journaux")));
    }

    [Fact]
    public void Magasin_ouvrir_recree_le_dossier_donc_interdit_avant_constat()
    {
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-des-ouvrir-" + Guid.NewGuid().ToString("N"));
        Assert.False(Directory.Exists(racine));
        _ = MagasinVigie.Ouvrir(racine);
        Assert.True(Directory.Exists(racine));
        Assert.False(EntreeDesinstallation.DejaRetireSansOuvrir(racine, new ServiceMemoire()));

        try
        {
            Directory.Delete(racine, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public void Second_passage_moteur_sans_dossier_reste_en_ordre()
    {
        using var cles = new MagasinClesEssai();
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-des-moteur-" + Guid.NewGuid().ToString("N"));
        var programme = Path.Combine(racine, "prog");
        var donnees = Path.Combine(racine, "donnees");
        Directory.CreateDirectory(programme);
        File.WriteAllText(Path.Combine(programme, "Vigie.App.exe"), "x");

        var moteur = new MoteurDesinstallation(
            new ElevationFixe(true),
            new ServiceMemoire(),
            new IconeMemoire(),
            new RaccourciMemoire(),
            new GestionnairePareFeuMemoire(),
            cles,
            new MisDeCoteMemoire(Path.Combine(racine, "mis")),
            new NotifierMemoire(),
            new AclMemoire());
        var resultat = moteur.Executer(new DemandeDesinstallation
        {
            DossierProgramme = programme,
            RacineDonnees = donnees,
            SupprimerDossierProgrammes = false,
            DelaiFermeture = TimeSpan.FromMilliseconds(300),
        });

        Assert.True(resultat.Ok);
        Assert.False(Directory.Exists(donnees));
        Assert.True(File.Exists(Path.Combine(programme, "Vigie.App.exe")));

        try
        {
            Directory.Delete(racine, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}
