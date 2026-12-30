using Vigie.Core.Almapro;

namespace Vigie.Core.Tests.Almapro;

public sealed class GardeCheminsAlmaProTests
{
    private readonly LecteurFichiersAlmaPro _lecteur = new();

    [Theory]
    [InlineData(@"C:\almapro\TraceDMP\x.log")]
    [InlineData(@"C:\almapro\TransactionJS\x.log")]
    [InlineData(@"C:\almapro\imageexterne\REP_1\IMG_1.pdf")]
    [InlineData(@"C:\almapro\exportalma\doc.pdf")]
    [InlineData(@"C:\almapro\DUMP\x.bin")]
    [InlineData(@"C:\svgalmapromysql-physique\fichier.bak")]
    [InlineData(@"C:\sauvegardes\ARCHIVE1\fichier.bak")]
    [InlineData(@"C:\almapro\foo\..\imageexterne\x.pdf")]
    [InlineData(@"C:\almapro\ClearMed.ini")]
    [InlineData(@"C:\almapro\majalmarecente.ini")]
    [InlineData(@"C:\almapro\AlmaPro2018\Almapro2018.ini")]
    [InlineData(@"C:\Program Files (x86)\Sauvegarde autonome AlmaPro MySQL\Sauvegarde autonome AlmaPro MySQL.wx")]
    [InlineData(@"C:\Program Files (x86)\Sauvegarde autonome AlmaPro MySQL\Sauvegarde\x.bak")]
    [InlineData(@"C:\BCB\Licence.exe")]
    [InlineData(@"C:\BCB\pbcb.inf")]
    [InlineData(@"C:\BCB\inca.xml")]
    [InlineData(@"C:\Program Files\FileZilla Server\FileZilla Server.xml")]
    [InlineData(@"C:\BCB\BCBUpdate\20261212.log")]
    public void Chemins_interdits(string chemin)
    {
        Assert.Equal(MotifLecture.CheminInterdit, _lecteur.RefuserChemin(chemin));
    }

    [Fact]
    public void Dump_ok_n_est_pas_un_faux_positif()
    {
        Assert.Null(_lecteur.RefuserChemin(@"C:\almapro\DUMP_ok\fichier.ini"));
    }

    [Fact]
    public void Datadir_dynamique_et_virtualstore()
    {
        _lecteur.AjouterDossierInterdit(@"C:\mysql\data");
        Assert.Equal(MotifLecture.CheminInterdit, _lecteur.RefuserChemin(@"C:\mysql\data\x"));
        Assert.Null(_lecteur.RefuserChemin(@"C:\Users\utilisateur\AppData\Local\VirtualStore\Windows\MedicalProject.ini"));
        Assert.Null(_lecteur.RefuserChemin(@"C:\Users\utilisateur\AppData\Local\VirtualStore\Windows\galss.ini"));
    }

    [Fact]
    public void Ajouter_et_evaluer_en_parallele()
    {
        var garde = new GardeCheminsAlmaPro();
        Parallel.For(0, 64, i =>
        {
            garde.AjouterDossierInterdit($@"C:\mysql\data{i}");
            _ = garde.Evaluer($@"C:\mysql\data{i}\ibdata1");
            _ = garde.Evaluer(@"C:\almapro\MedicalProject.ini");
        });

        Assert.Equal(MotifLecture.CheminInterdit, garde.Evaluer(@"C:\mysql\data0\ibdata1"));
        Assert.Equal(MotifLecture.CheminInterdit, garde.Evaluer(@"C:\mysql\data63\x"));
        Assert.Null(garde.Evaluer(@"C:\Windows\MedicalProject.ini"));
    }

    [Fact]
    public void Journal_bcb_refuse_a_l_ouverture()
    {
        var dossier = Path.Combine(Path.GetTempPath(), "vigie-bcbupd-" + Guid.NewGuid().ToString("N"), "BCBUpdate");
        Directory.CreateDirectory(dossier);
        var cible = Path.Combine(dossier, "20261212.log");
        File.Copy(RacineFixtures.FichierBcb("bcbupdate-20261212.log"), cible);
        try
        {
            var lecture = _lecteur.LireAlmaver(cible);
            Assert.Equal(StatutLecture.Refuse, lecture.Statut);
            Assert.Equal(MotifLecture.CheminInterdit, lecture.Motif);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(dossier)!, recursive: true);
        }
    }
}
