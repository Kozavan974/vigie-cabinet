using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Vigie.Service.Installation;
using Vigie.Service.Reseau;

namespace Vigie.Service.Tests.Installation;

public sealed class MoteurDesinstallationTests
{
    [Fact]
    public void Retire_artefacts_et_preserve_rapports()
    {
        using var cles = new MagasinClesEssai();
        cles.CreerCle(AutoriteCabinet.NomConteneurPoste).Dispose();
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-des-" + Guid.NewGuid().ToString("N"));
        var programme = Path.Combine(racine, "prog");
        var rapports = Path.Combine(racine, "Documents", "Vigie", "Rapports");
        var donnees = Path.Combine(racine, "donnees");
        Directory.CreateDirectory(programme);
        Directory.CreateDirectory(rapports);
        File.WriteAllText(Path.Combine(rapports, "rapport.html"), "ok");
        var magasin = MagasinVigie.Ouvrir(donnees);
        var etat = magasin.Etat;
        etat.Role = "posteCabinet";
        magasin.EcrireEtat(etat);

        var service = new ServiceMemoire();
        service.CreerEtConfigurer("x");
        service.Demarrer();
        var icone = new IconeMemoire();
        icone.Inscrire("tray");
        var raccourci = new RaccourciMemoire();
        raccourci.Creer("app");
        var pareFeu = new GestionnairePareFeuMemoire();
        pareFeu.AppliquerReglesPermanentes([]);
        var mis = new MisDeCoteMemoire(Path.Combine(racine, "mis"));
        mis.Fichiers = true;
        var notifier = new NotifierMemoire();

        var moteur = new MoteurDesinstallation(
            new ElevationFixe(true),
            service,
            icone,
            raccourci,
            pareFeu,
            cles,
            mis,
            notifier,
            new AclMemoire());
        var resultat = moteur.Executer(new DemandeDesinstallation
        {
            DossierProgramme = programme,
            RacineDonnees = donnees,
            DossierRapports = rapports,
            DossierMisDeCote = mis.DossierDestination,
            ChoixFichiers = ChoixFichiersMisDeCote.Garder,
            DelaiFermeture = TimeSpan.FromMilliseconds(300),
        });

        Assert.True(resultat.Ok);
        Assert.False(service.Existe);
        Assert.False(icone.Inscrite);
        Assert.False(raccourci.Present);
        Assert.False(pareFeu.AReglesPermanentes);
        Assert.Null(cles.OuvrirCle(AutoriteCabinet.NomConteneurPoste));
        Assert.False(Directory.Exists(donnees));
        Assert.False(Directory.Exists(programme));
        Assert.True(File.Exists(Path.Combine(rapports, "rapport.html")));
        Assert.Equal(ChoixFichiersMisDeCote.Garder, mis.DernierChoix);
        Assert.True(mis.NoteCreee);
        Assert.True(File.Exists(Path.Combine(mis.DossierDestination, "LISEZMOI.txt")));
        Assert.Equal(1, notifier.Appels);

        try
        {
            Directory.Delete(racine, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public void Conserve_dossier_programme_si_inno_le_retire()
    {
        using var cles = new MagasinClesEssai();
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-des2-" + Guid.NewGuid().ToString("N"));
        var programme = Path.Combine(racine, "prog");
        var donnees = Path.Combine(racine, "donnees");
        Directory.CreateDirectory(programme);
        File.WriteAllText(Path.Combine(programme, "Vigie.App.exe"), "x");
        Directory.CreateDirectory(donnees);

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
        Assert.True(Directory.Exists(programme));
        Assert.True(File.Exists(Path.Combine(programme, "Vigie.App.exe")));
        Assert.False(Directory.Exists(donnees));

        try
        {
            Directory.Delete(racine, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public void Second_passage_apres_retrait_reussi_reste_en_ordre()
    {
        using var cles = new MagasinClesEssai();
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-des4-" + Guid.NewGuid().ToString("N"));
        var programme = Path.Combine(racine, "prog");
        var donnees = Path.Combine(racine, "donnees");
        Directory.CreateDirectory(programme);
        File.WriteAllText(Path.Combine(programme, "Vigie.App.exe"), "x");
        Directory.CreateDirectory(donnees);
        var magasin = MagasinVigie.Ouvrir(donnees);
        magasin.EcrireEtat(magasin.Etat);

        var service = new ServiceMemoire();
        service.CreerEtConfigurer("x");
        service.Demarrer();
        var moteur = new MoteurDesinstallation(
            new ElevationFixe(true),
            service,
            new IconeMemoire(),
            new RaccourciMemoire(),
            new GestionnairePareFeuMemoire(),
            cles,
            new MisDeCoteMemoire(Path.Combine(racine, "mis")),
            new NotifierMemoire(),
            new AclMemoire());
        var demande = new DemandeDesinstallation
        {
            DossierProgramme = programme,
            RacineDonnees = donnees,
            SupprimerDossierProgrammes = false,
            DelaiFermeture = TimeSpan.FromMilliseconds(300),
        };

        var premier = moteur.Executer(demande);
        Assert.True(premier.Ok);
        Assert.False(Directory.Exists(donnees));
        Assert.False(service.Existe);

        var second = moteur.Executer(demande);
        Assert.True(second.Ok);
        Assert.True(Directory.Exists(programme));
        Assert.False(Directory.Exists(donnees));

        try
        {
            Directory.Delete(racine, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public void Protection_active_refuse_sans_j35()
    {
        using var cles = new MagasinClesEssai();
        var moteur = new MoteurDesinstallation(
            new ElevationFixe(true),
            new ServiceMemoire(),
            new IconeMemoire(),
            new RaccourciMemoire(),
            new GestionnairePareFeuMemoire(),
            cles,
            new MisDeCoteMemoire(Path.GetTempPath()),
            new NotifierMemoire(),
            new AclMemoire());
        var resultat = moteur.Executer(new DemandeDesinstallation
        {
            DossierProgramme = Path.GetTempPath(),
            RacineDonnees = Path.GetTempPath(),
            ProtectionActive = true,
            CodeProtection = "x",
        });
        Assert.False(resultat.Ok);
        Assert.Equal("protectionIndisponible", resultat.Motif);
    }

    [Fact]
    public void Echec_explicite_si_desinstallation_incomplete()
    {
        using var cles = new MagasinClesEssai();
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-des3-" + Guid.NewGuid().ToString("N"));
        var programme = Path.Combine(racine, "prog");
        var donnees = Path.Combine(racine, "donnees");
        Directory.CreateDirectory(programme);
        Directory.CreateDirectory(donnees);
        var verrou = Path.Combine(donnees, "occupe.bin");
        File.WriteAllText(verrou, "x");
        using var flux = new FileStream(verrou, FileMode.Open, FileAccess.Read, FileShare.None);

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

        Assert.False(resultat.Ok);
        Assert.Equal("incomplet", resultat.Motif);
        Assert.True(Directory.Exists(donnees));

        flux.Dispose();
        try
        {
            Directory.Delete(racine, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}
