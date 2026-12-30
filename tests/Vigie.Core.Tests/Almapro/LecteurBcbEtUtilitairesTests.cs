using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using Vigie.Core.Almapro;

namespace Vigie.Core.Tests.Almapro;

public sealed class LecteurBcbEtUtilitairesTests
{
    private readonly LecteurFichiersAlmaPro _lecteur = new();

    [Fact]
    public void BcbVersions_synthetique()
    {
        var lecture = _lecteur.LireBcbVersions(RacineFixtures.FichierBcb("bcbVersions-synthetique.bin"));
        Assert.True(lecture.EstLu);
        Assert.Equal("05/2027", lecture.Valeur!.DateExpiration);
        Assert.Equal("01/02/2026", lecture.Valeur.DateMaj);
        Assert.Equal("20/01/2026", lecture.Valeur.DateFichiers);
        Assert.Equal("5.2.1.5", lecture.Valeur.VersionDll);
        Assert.Equal("Medecin", lecture.Valeur.TypeAbonnement);
        Assert.Equal(@"C:\BCB", lecture.Valeur.CheminCtree);
        Assert.Equal(1L, lecture.Valeur.ErreurConnexion);
        Assert.Equal(1797086160670L, lecture.Valeur.GeneratedTime);
        var json = JsonSerializer.Serialize(lecture.Valeur);
        Assert.DoesNotContain("XXXXXXXX", json, StringComparison.Ordinal);
        Assert.DoesNotContain("00 0 00000 0", json, StringComparison.Ordinal);
        Assert.DoesNotContain("codeBcb", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("noAdeli", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("05/2027", lecture.Valeur.DateExpiration);
    }

    [Fact]
    public void BcbVersions_x86_meme_lecteur()
    {
        var source = RacineFixtures.FichierBcb("bcbVersions-synthetique.bin");
        var cible = Path.Combine(Path.GetTempPath(), "bcbVersions_x86.bin");
        File.Copy(source, cible, overwrite: true);
        try
        {
            var lecture = _lecteur.LireBcbVersions(cible);
            Assert.Equal("05/2027", lecture.Valeur!.DateExpiration);
        }
        finally
        {
            File.Delete(cible);
        }
    }

    [Fact]
    public void Update_act_synthetique()
    {
        var lecture = _lecteur.LireBcbAction(RacineFixtures.FichierBcb("update_1-synthetique.act"));
        Assert.True(lecture.EstLu);
        Assert.Equal("20260120", lecture.Valeur!.VersionDate);
        Assert.Equal("Mise à jour de FEVRIER 2026", lecture.Valeur.UpdateDescription);
        Assert.Equal(lecture.Valeur.FileSize, lecture.Valeur.DownloadedSize);
        Assert.Equal("Setup.exe", lecture.Valeur.FileToLaunch);
        var versions = _lecteur.LireBcbVersions(RacineFixtures.FichierBcb("bcbVersions-synthetique.bin"));
        Assert.Equal("20/01/2026", versions.Valeur!.DateFichiers);
    }

    [Fact]
    public void Binaire_trop_gros_mauvaise_classe_longueur()
    {
        var gros = Path.Combine(Path.GetTempPath(), "vigie-bcb-" + Guid.NewGuid() + ".bin");
        File.WriteAllBytes(gros, new byte[4097]);
        var mauvaise = Path.Combine(Path.GetTempPath(), "vigie-classe-" + Guid.NewGuid() + ".bin");
        File.WriteAllBytes(mauvaise, FabriquerBcbInfo(classe: "fr.resip.exchange.Autre"));
        var negatif = Path.Combine(Path.GetTempPath(), "vigie-neg-" + Guid.NewGuid() + ".bin");
        File.WriteAllBytes(negatif, [0xAC, 0xED, 0x00, 0x05, 0x73, 0x72, 0xFF, 0xFF]);
        try
        {
            Assert.Equal(MotifLecture.TropGros, _lecteur.LireBcbVersions(gros).Motif);
            Assert.Equal(MotifLecture.BinaireInvalide, _lecteur.LireBcbVersions(mauvaise).Motif);
            Assert.Equal(MotifLecture.BinaireInvalide, _lecteur.LireBcbVersions(negatif).Motif);
        }
        finally
        {
            File.Delete(gros);
            File.Delete(mauvaise);
            File.Delete(negatif);
        }
    }

    [Fact]
    public void Piege_78_70_dans_dateExpiration_et_reference_apres_secret()
    {
        var octets = File.ReadAllBytes(RacineFixtures.FichierBcb("bcbVersions-synthetique.bin"));
        Assert.Contains("dateExpiration", Encoding.ASCII.GetString(octets));
        var lecture = _lecteur.LireBcbVersions(RacineFixtures.FichierBcb("bcbVersions-synthetique.bin"));
        Assert.Equal("05/2027", lecture.Valeur!.DateExpiration);

        var avecRef = Path.Combine(Path.GetTempPath(), "vigie-ref-" + Guid.NewGuid() + ".bin");
        File.WriteAllBytes(avecRef, FabriquerAvecReferenceApresSecret());
        try
        {
            var lu = _lecteur.LireBcbVersions(avecRef);
            Assert.True(lu.EstLu);
            Assert.Equal("05/2027", lu.Valeur!.DateExpiration);
            var json = JsonSerializer.Serialize(lu.Valeur);
            Assert.DoesNotContain("SECRET", json, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(avecRef);
        }
    }

    [Fact]
    public void BcbInfo_nombre_de_champs_incoherent()
    {
        var chemin = Path.Combine(Path.GetTempPath(), "vigie-nfields-" + Guid.NewGuid() + ".bin");
        File.WriteAllBytes(chemin, FabriquerBcbInfoChampsIncoherents());
        try
        {
            var lecture = _lecteur.LireBcbVersions(chemin);
            Assert.Equal(StatutLecture.Illisible, lecture.Statut);
            Assert.Equal(MotifLecture.BinaireInvalide, lecture.Motif);
        }
        finally
        {
            File.Delete(chemin);
        }
    }

    [Fact]
    public void BcbInfo_utf8_invalide()
    {
        var chemin = Path.Combine(Path.GetTempPath(), "vigie-utf8-" + Guid.NewGuid() + ".bin");
        File.WriteAllBytes(chemin, FabriquerBcbInfoUtf8Invalide());
        try
        {
            var lecture = _lecteur.LireBcbVersions(chemin);
            Assert.Equal(StatutLecture.Illisible, lecture.Statut);
            Assert.Equal(MotifLecture.BinaireInvalide, lecture.Motif);
        }
        finally
        {
            File.Delete(chemin);
        }
    }

    [Fact]
    public void Releves_bcb_presents_sans_parcours()
    {
        Assert.True(File.Exists(RacineFixtures.FichierBcb("liste-C-BCB.txt")));
        Assert.True(File.Exists(RacineFixtures.FichierBcb("releve-bibliotheques.txt")));
        Assert.True(File.Exists(RacineFixtures.FichierBcb("releve-bcbupdate-et-update.txt")));
        Assert.True(File.Exists(RacineFixtures.FichierBcb("LISEZMOI.md")));
    }

    [Fact]
    public void Comparateur_version()
    {
        Assert.True(VersionAlmaPro.Comparer("4.4.10.0", "4.4.9.0") > 0);
        Assert.Equal(0, VersionAlmaPro.Comparer("4.3.0", "4.3.0.0"));
        Assert.Null(VersionAlmaPro.Comparer("4.4.x.0", "4.4.1.3"));
        Assert.Equal("4.4.1 révision 3", VersionAlmaPro.Afficher("4.4.1.3"));
        Assert.Equal("4.3.0 révision 0", VersionAlmaPro.Afficher("4.3.0"));
    }

    [Fact]
    public void Architecture_pe_32_64_et_non_pe()
    {
        var pe64 = Path.Combine(Path.GetTempPath(), "vigie-pe64-" + Guid.NewGuid() + ".dll");
        var pe32 = Path.Combine(Path.GetTempPath(), "vigie-pe32-" + Guid.NewGuid() + ".dll");
        var nonPe = Path.Combine(Path.GetTempPath(), "vigie-ne-" + Guid.NewGuid() + ".dll");
        File.WriteAllBytes(pe64, FabriquerPe(0x8664));
        File.WriteAllBytes(pe32, FabriquerPe(0x014C));
        File.WriteAllBytes(nonPe, FabriquerMzSansPe());
        try
        {
            Assert.Equal(ArchitecturePe.Bits64, LecteurArchitecturePe.Lire(pe64).Valeur);
            Assert.Equal(ArchitecturePe.Bits32, LecteurArchitecturePe.Lire(pe32).Valeur);
            Assert.Equal(ArchitecturePe.Absente, LecteurArchitecturePe.Lire(nonPe).Valeur);
        }
        finally
        {
            File.Delete(pe64);
            File.Delete(pe32);
            File.Delete(nonPe);
        }
    }

    private static byte[] FabriquerPe(ushort machine)
    {
        var octets = new byte[128];
        octets[0] = (byte)'M';
        octets[1] = (byte)'Z';
        BinaryPrimitives.WriteInt32LittleEndian(octets.AsSpan(0x3C, 4), 64);
        octets[64] = (byte)'P';
        octets[65] = (byte)'E';
        BinaryPrimitives.WriteUInt16LittleEndian(octets.AsSpan(68, 2), machine);
        return octets;
    }

    private static byte[] FabriquerMzSansPe()
    {
        var octets = new byte[64];
        octets[0] = (byte)'M';
        octets[1] = (byte)'Z';
        BinaryPrimitives.WriteInt32LittleEndian(octets.AsSpan(0x3C, 4), 32);
        octets[32] = (byte)'N';
        octets[33] = (byte)'E';
        return octets;
    }

    private static byte[] FabriquerBcbInfoChampsIncoherents()
    {
        using var ms = new MemoryStream();
        ms.Write([0xAC, 0xED, 0x00, 0x05, 0x73, 0x72]);
        EcrireUtf(ms, "fr.resip.exchange.BcbInfo");
        ms.Write(new byte[8]);
        ms.WriteByte(0x02);
        ms.Write([0x00, 0x03]); // annonce 3 champs
        ms.WriteByte((byte)'L');
        EcrireUtf(ms, "dateExpiration");
        ms.WriteByte(0x74);
        EcrireUtf(ms, "Ljava/lang/String;");
        ms.WriteByte((byte)'L');
        EcrireUtf(ms, "cheminCtree");
        ms.WriteByte(0x71);
        ms.Write([0x00, 0x7E, 0x00, 0x01]);
        ms.WriteByte(0x78); // seulement 2 champs décrits
        ms.WriteByte(0x70);
        ms.WriteByte(0x74);
        EcrireUtf(ms, "05/2027");
        ms.WriteByte(0x74);
        EcrireUtf(ms, @"C:\BCB");
        return ms.ToArray();
    }

    private static byte[] FabriquerBcbInfoUtf8Invalide()
    {
        using var ms = new MemoryStream();
        ms.Write([0xAC, 0xED, 0x00, 0x05, 0x73, 0x72]);
        EcrireUtf(ms, "fr.resip.exchange.BcbInfo");
        ms.Write(new byte[8]);
        ms.WriteByte(0x02);
        ms.Write([0x00, 0x01]);
        ms.WriteByte((byte)'L');
        EcrireUtf(ms, "dateExpiration");
        ms.WriteByte(0x74);
        EcrireUtf(ms, "Ljava/lang/String;");
        ms.WriteByte(0x78);
        ms.WriteByte(0x70);
        ms.WriteByte(0x74);
        ms.WriteByte(0x00);
        ms.WriteByte(0x02);
        ms.WriteByte(0xFF);
        ms.WriteByte(0xFE);
        return ms.ToArray();
    }

    private static byte[] FabriquerBcbInfo(string classe)
    {
        using var ms = new MemoryStream();
        ms.Write([0xAC, 0xED, 0x00, 0x05, 0x73, 0x72]);
        EcrireUtf(ms, classe);
        ms.Write(new byte[8]);
        ms.WriteByte(0x02);
        ms.Write([0x00, 0x00]);
        ms.WriteByte(0x78);
        ms.WriteByte(0x70);
        return ms.ToArray();
    }

    private static byte[] FabriquerAvecReferenceApresSecret()
    {
        using var ms = new MemoryStream();
        ms.Write([0xAC, 0xED, 0x00, 0x05, 0x73, 0x72]);
        EcrireUtf(ms, "fr.resip.exchange.BcbInfo");
        ms.Write(new byte[8]);
        ms.WriteByte(0x02);
        ms.Write([0x00, 0x03]);
        ms.WriteByte((byte)'L');
        EcrireUtf(ms, "codeBcb");
        ms.WriteByte(0x74);
        EcrireUtf(ms, "Ljava/lang/String;");
        ms.WriteByte((byte)'L');
        EcrireUtf(ms, "dateExpiration");
        ms.WriteByte(0x71);
        ms.Write([0x00, 0x7E, 0x00, 0x01]);
        ms.WriteByte((byte)'L');
        EcrireUtf(ms, "cheminCtree");
        ms.WriteByte(0x71);
        ms.Write([0x00, 0x7E, 0x00, 0x01]);
        ms.WriteByte(0x78);
        ms.WriteByte(0x70);
        ms.WriteByte(0x74);
        EcrireUtf(ms, "SECRET");
        ms.WriteByte(0x74);
        EcrireUtf(ms, "05/2027");
        ms.WriteByte(0x71);
        ms.Write([0x00, 0x7E, 0x00, 0x03]); // référence vers codeBcb sauté (handle 3)
        return ms.ToArray();
    }

    private static void EcrireUtf(Stream flux, string texte)
    {
        var octets = Encoding.UTF8.GetBytes(texte);
        flux.WriteByte((byte)(octets.Length >> 8));
        flux.WriteByte((byte)octets.Length);
        flux.Write(octets);
    }
}
