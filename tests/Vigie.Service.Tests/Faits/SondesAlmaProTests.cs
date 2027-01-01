using Vigie.Service.Faits;
using Vigie.Service.Installation;

namespace Vigie.Service.Tests.Faits;

public sealed class SondesAlmaProTests
{
    [Fact]
    public void DossierAlmapro_trouver_reste_c_almapro_si_absent()
    {
        var trouve = DossierAlmapro.Trouver();
        Assert.False(string.IsNullOrWhiteSpace(trouve));
        if (!Directory.Exists(trouve))
        {
            Assert.Equal(@"C:\almapro", trouve);
        }
    }

    [Fact]
    public void DossierAlmapro_trouver_ou_defaut_sans_separateur_final()
    {
        var trouve = DossierAlmapro.TrouverOuDefaut();
        Assert.False(trouve.EndsWith('\\') || trouve.EndsWith('/'));
    }

    [Fact]
    public void Bibliotheques_aucun_wdvm_signale()
    {
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-wd-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(racine);
        try
        {
            File.WriteAllText(Path.Combine(racine, "AlmaProV4.exe"), "x");
            var lecture = new BibliothequesAlmaproWindows().Lire(racine, []);
            Assert.True(lecture.DossierAccessible);
            Assert.True(lecture.AucunWdVm);
            Assert.Null(lecture.Famille);
        }
        finally
        {
            Directory.Delete(racine, recursive: true);
        }
    }

    [Fact]
    public void Bibliotheques_fileversion_vide_est_incoherence()
    {
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-wdv-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(racine);
        try
        {
            File.WriteAllText(Path.Combine(racine, "wd300vm.dll"), "pas-une-dll");
            File.WriteAllText(Path.Combine(racine, "dmp-connect.dll"), "x");
            File.WriteAllText(Path.Combine(racine, "mssconnect.dll"), "x");
            var lecture = new BibliothequesAlmaproWindows().Lire(racine, []);
            Assert.False(lecture.AucunWdVm);
            Assert.Equal(300, lecture.Famille);
            Assert.True(lecture.VersionsIncoherentes);
        }
        finally
        {
            Directory.Delete(racine, recursive: true);
        }
    }

    [Fact]
    public void Resolveur_bdmed_dossier_local_absent()
    {
        var manquant = Path.Combine(Path.GetTempPath(), "Vigie-bdmed-absent-" + Guid.NewGuid().ToString("N"));
        var resolution = new ResolveurDossierBdmedWindows().Resoudre(manquant);
        Assert.False(resolution.Present);
        Assert.Equal(manquant, resolution.Dossier);
    }

    [Fact]
    public void ParserDateDmtf_offset_positif_conserve_microsecondes()
    {
        var lu = DefenderDetectionsWindows.ParserDateDmtf("20261212143015.123456+240");
        Assert.NotNull(lu);
        Assert.Equal(TimeSpan.FromHours(4), lu.Value.Offset);
        Assert.Equal(2026, lu.Value.Year);
        Assert.Equal(12, lu.Value.Month);
        Assert.Equal(12, lu.Value.Day);
        Assert.Equal(14, lu.Value.Hour);
        Assert.Equal(30, lu.Value.Minute);
        Assert.Equal(15, lu.Value.Second);
        Assert.Equal(123456 * 10L, lu.Value.Ticks % TimeSpan.TicksPerSecond);
    }

    [Fact]
    public void ParserDateDmtf_offset_negatif()
    {
        var lu = DefenderDetectionsWindows.ParserDateDmtf("20261212143015.000000-300");
        Assert.NotNull(lu);
        Assert.Equal(TimeSpan.FromHours(-5), lu.Value.Offset);
    }

    [Fact]
    public void ParserDateDmtf_offset_nul_est_utc()
    {
        var lu = DefenderDetectionsWindows.ParserDateDmtf("20261212143015.000000+000");
        Assert.NotNull(lu);
        Assert.Equal(TimeSpan.Zero, lu.Value.Offset);
    }

    [Theory]
    [InlineData("00000000000000.000000+000")]
    [InlineData("20261212143015.123456+***")]
    [InlineData("20261212143015.123456:000")]
    [InlineData("20261212143015.123456+24")]
    [InlineData("20261212143015.123456+900")]
    public void ParserDateDmtf_invalide_rend_null(string texte)
    {
        Assert.Null(DefenderDetectionsWindows.ParserDateDmtf(texte));
    }
}
