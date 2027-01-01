using Vigie.Core;
using Vigie.Core.Faits;
using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Faits;

public sealed class CollecteurFaitsAlmaProEtSav06Tests
{
    [Fact]
    public void Defender_interroge_meme_si_programme_absent()
    {
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-alm-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(racine);
        try
        {
            var defender = new DefenderEspion();
            var collecteur = Collecteur(racine, defender);
            var faits = collecteur.Lire();
            Assert.False(faits.AlmaProV4Present);
            Assert.True(defender.Appele);
            Assert.Equal(racine, defender.Dossier);
        }
        finally
        {
            Directory.Delete(racine, recursive: true);
        }
    }

    [Fact]
    public void Lecture_legere_n_interroge_ni_defender_ni_versions()
    {
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-alm-leger-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(racine);
        try
        {
            var defender = new DefenderEspion();
            var libs = new LibsEspion();
            var collecteur = Collecteur(racine, defender, libs);
            _ = collecteur.Lire(Cout.Leger);
            Assert.False(defender.Appele);
            Assert.False(libs.Appele);
            _ = collecteur.Lire(Cout.Lourd);
            Assert.True(defender.Appele);
            Assert.True(libs.Appele);
        }
        finally
        {
            Directory.Delete(racine, recursive: true);
        }
    }

    [Fact]
    public void Sav06_repli_my_ini_si_uninstall_sans_chemin_lisible()
    {
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-sav06-" + Guid.NewGuid().ToString("N"));
        var alma = Path.Combine(racine, "almapro");
        Directory.CreateDirectory(alma);
        var myIni = Path.Combine(racine, "my.ini");
        File.WriteAllText(myIni, "[mysqld]\r\nport=3306\r\ndatadir=" + Path.Combine(racine, "data") + "\r\n");
        Directory.CreateDirectory(Path.Combine(racine, "data"));
        try
        {
            var collecteur = new CollecteurFaitsSauvegarde(
                new MetaVides(),
                new ActiviteVide(),
                new EspaceVide(),
                new DisquesFixes(),
                new SyncVide(),
                new ModuleVide(),
                () => new EtatPoste(),
                () => alma,
                dossierWindows: () => racine,
                repliMyIni: () => myIni);
            var faits = collecteur.Lire();
            Assert.Equal(Path.Combine(racine, "data"), faits.Datadir);
            Assert.Null(faits.NoteMyIni);
        }
        finally
        {
            Directory.Delete(racine, recursive: true);
        }
    }

    private static CollecteurFaitsAlmaPro Collecteur(
        string dossier,
        DefenderEspion defender,
        ISondeBibliothequesAlmaPro? libs = null) =>
        new(
            new MysqlVide(),
            new PareFeuVide(),
            new PartagesVides(),
            new DroitsVides(),
            defender,
            libs ?? new LibsVides(),
            new CopieVide(),
            new BdmedFixe(),
            () => dossier,
            dossierWindows: () => dossier);

    private sealed class DefenderEspion : ISondeDefenderAlmaPro
    {
        public bool Appele { get; private set; }

        public string? Dossier { get; private set; }

        public LectureDefenderAlmaPro Lire(string dossierAlmapro)
        {
            Appele = true;
            Dossier = dossierAlmapro;
            return new LectureDefenderAlmaPro();
        }
    }

    private sealed class MysqlVide : ISondeServiceMysql
    {
        public LectureServiceMysql Lire(string? cheminMyIniPrefere) => new();
    }

    private sealed class PareFeuVide : ISondePareFeuAlmaPro
    {
        public LecturePareFeuAlmaPro Lire() => new();
    }

    private sealed class PartagesVides : ISondePartagesAlmaPro
    {
        public LecturePartagesAlmaPro Lire() => new();
    }

    private sealed class DroitsVides : ISondeDroitsNtfs
    {
        public DroitsDossierFaits Lire(string dossier) => new();
    }

    private sealed class LibsVides : ISondeBibliothequesAlmaPro
    {
        public LectureBibliothequesAlmaPro Lire(string dossierAlmapro, IReadOnlyList<string> fichiersReference) =>
            new() { DossierAccessible = Directory.Exists(dossierAlmapro), AucunWdVm = true };
    }

    private sealed class LibsEspion : ISondeBibliothequesAlmaPro
    {
        public bool Appele { get; private set; }

        public LectureBibliothequesAlmaPro Lire(string dossierAlmapro, IReadOnlyList<string> fichiersReference)
        {
            Appele = true;
            return new LectureBibliothequesAlmaPro
            {
                DossierAccessible = Directory.Exists(dossierAlmapro),
                AucunWdVm = true,
            };
        }
    }

    private sealed class CopieVide : ISondeCopieProfil
    {
        public string? VersionCopie() => null;
    }

    private sealed class BdmedFixe : IResolveurDossierBdmed
    {
        public ResolutionBdmed Resoudre(string? cheminMed) =>
            new() { Dossier = @"C:\BCB\BDMED", Present = false };
    }

    private sealed class MetaVides : IMetadonneesSauvegarde
    {
        public AccesDossier Acces(string dossier) => AccesDossier.Absent;

        public IReadOnlyList<MetadonneeFichierFaits> Lister(string dossier) => [];
    }

    private sealed class ActiviteVide : IActiviteAlmaPro
    {
        public DateOnly? DebutHistorique => null;

        public int JoursOuvertureObserves => 0;

        public int CompterJoursOuverture(DateOnly depuisExclu, DateOnly jusquInclus) => 0;
    }

    private sealed class EspaceVide : IEspaceVolume
    {
        public long? LibreOctets(string chemin) => null;
    }

    private sealed class DisquesFixes : IDisquePhysique
    {
        public IReadOnlyList<int>? Numeros(string chemin) => [0];
    }

    private sealed class SyncVide : IRacinesSynchronisation
    {
        public string? ServicePour(string chemin) => null;
    }

    private sealed class ModuleVide : IModuleSauvegardeAutonome
    {
        public bool ProgrammePresent => false;

        public bool ProcessusEnCours => false;

        public bool InscritDemarrage => false;

        public bool SessionInteractiveOuverte => false;
    }
}
