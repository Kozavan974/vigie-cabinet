using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Stockage;

public sealed class EnumerationEtCheminsTests
{
    [Fact]
    public void Contient_pfx_detecte_fichier_normal_et_cache_sans_planter_si_sous_dossier_inaccessible()
    {
        using var dossier = new DossierEssai();
        var lisible = Path.Combine(dossier.Racine, "autorite");
        Directory.CreateDirectory(lisible);
        File.WriteAllText(Path.Combine(lisible, "poste.pfx"), "essai");
        var cache = Path.Combine(lisible, "cache.pfx");
        File.WriteAllText(cache, "essai");
        File.SetAttributes(cache, FileAttributes.Hidden);

        var interdit = Path.Combine(dossier.Racine, "interdit");
        Directory.CreateDirectory(interdit);
        File.WriteAllText(Path.Combine(interdit, "secret.pfx"), "essai");
        var aclPosee = EssayerInterdire(interdit);
        try
        {
            Assert.True(EnumerationDossierVigie.ContientFichierPfx(dossier.Racine));
        }
        finally
        {
            if (aclPosee)
            {
                RestaurerAcces(interdit);
            }
        }
    }

    [Fact]
    public void Ouvrir_n_avale_plus_une_ioexception_si_secrets_est_un_fichier()
    {
        using var dossier = new DossierEssai();
        File.WriteAllText(Path.Combine(dossier.Racine, "secrets"), "pas-un-dossier");

        Assert.ThrowsAny<IOException>(() => MagasinVigie.Ouvrir(dossier.Racine));
    }

    [Fact]
    public void Temporaire_cache_est_supprime_et_lien_ignore()
    {
        using var dossier = new DossierEssai();
        dossier.Ouvrir();
        var temporaire = Path.Combine(dossier.Racine, "etat.json.vigie-tmp");
        File.WriteAllText(temporaire, "tmp");
        File.SetAttributes(temporaire, FileAttributes.Hidden);

        var dehors = Path.Combine(Path.GetTempPath(), "Vigie-essai-hors-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dehors);
        var tmpCible = Path.Combine(dehors, "ailleurs.vigie-tmp");
        File.WriteAllText(tmpCible, "tmp");
        var lien = Path.Combine(dossier.Racine, "lien-temp");
        try
        {
            CreerLienOuJonction(lien, dehors);
            Assert.NotEqual(0, (int)(File.GetAttributes(lien) & FileAttributes.ReparsePoint));

            dossier.Ouvrir();

            Assert.False(File.Exists(temporaire));
            Assert.True(File.Exists(tmpCible));
        }
        finally
        {
            try
            {
                if (ReparseExiste(lien))
                {
                    Directory.Delete(lien);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }

            try
            {
                if (Directory.Exists(dehors))
                {
                    Directory.Delete(dehors, recursive: true);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    [Fact]
    public void Temporaire_verrouille_ne_fait_pas_echouer_l_ouverture()
    {
        using var dossier = new DossierEssai();
        dossier.Ouvrir();
        var temporaire = Path.Combine(dossier.Racine, "garde.vigie-tmp");
        using (var flux = new FileStream(temporaire, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            flux.WriteByte(1);
            var magasin = dossier.Ouvrir();
            Assert.Equal("posteCabinet", magasin.Etat.Role);
            Assert.True(File.Exists(temporaire));
        }
    }

    [Fact]
    public void Journal_reutilise_le_fichier_courant_entre_deux_ouvertures()
    {
        using var dossier = new DossierEssai();
        var journaux = Path.Combine(dossier.Racine, "journaux");
        Directory.CreateDirectory(journaux);
        var premier = new JournalTechnique(journaux, LimitesStockage.Production, TimeProvider.System);
        premier.Noter("Appairage client ; decouverte ; serveur trouve.");
        var second = new JournalTechnique(journaux, LimitesStockage.Production, TimeProvider.System);
        second.Noter("Appairage client ; etape ; saisie.");

        var fichiers = Directory.GetFiles(journaux, "journal-*.log");
        Assert.Single(fichiers);
        var texte = File.ReadAllText(fichiers[0]);
        Assert.Contains("serveur trouve.", texte, StringComparison.Ordinal);
        Assert.Contains("etape ; saisie.", texte, StringComparison.Ordinal);
    }

    private static void CreerLienOuJonction(string lien, string cible)
    {
        try
        {
            Directory.CreateSymbolicLink(lien, cible);
            return;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        Directory.CreateDirectory(lien);
        if (!PoserJonction(lien, Path.GetFullPath(cible)))
        {
            throw new InvalidOperationException("Lien ou jonction impossible.");
        }
    }

    private static bool ReparseExiste(string chemin)
    {
        try
        {
            return (File.GetAttributes(chemin) & FileAttributes.ReparsePoint) != 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FileNotFoundException or DirectoryNotFoundException)
        {
            return false;
        }
    }

    private static bool PoserJonction(string lien, string cible)
    {
        var substitut = @"\??\" + cible;
        var octetsSubstitut = Encoding.Unicode.GetBytes(substitut);
        var octetsAffichage = Encoding.Unicode.GetBytes(cible);
        var tailleChemin = octetsSubstitut.Length + 2 + octetsAffichage.Length + 2;
        var tailleDonnees = 8 + tailleChemin;
        var tampon = new byte[8 + tailleDonnees];
        BitConverter.TryWriteBytes(tampon.AsSpan(0, 4), 0xA0000003);
        BitConverter.TryWriteBytes(tampon.AsSpan(4, 2), (ushort)tailleDonnees);
        BitConverter.TryWriteBytes(tampon.AsSpan(10, 2), (ushort)octetsSubstitut.Length);
        BitConverter.TryWriteBytes(tampon.AsSpan(12, 2), (ushort)(octetsSubstitut.Length + 2));
        BitConverter.TryWriteBytes(tampon.AsSpan(14, 2), (ushort)octetsAffichage.Length);
        octetsSubstitut.CopyTo(tampon.AsSpan(16));
        octetsAffichage.CopyTo(tampon.AsSpan(16 + octetsSubstitut.Length + 2));

        using var handle = CreateFile(
            lien,
            0x40000000,
            7,
            IntPtr.Zero,
            3,
            0x02000000 | 0x00200000,
            IntPtr.Zero);
        if (handle.IsInvalid)
        {
            return false;
        }

        return DeviceIoControl(
            handle,
            0x000900A4,
            tampon,
            (uint)tampon.Length,
            IntPtr.Zero,
            0,
            out _,
            IntPtr.Zero);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        IntPtr lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        IntPtr hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(
        SafeFileHandle hDevice,
        uint dwIoControlCode,
        byte[] lpInBuffer,
        uint nInBufferSize,
        IntPtr lpOutBuffer,
        uint nOutBufferSize,
        out uint lpBytesReturned,
        IntPtr lpOverlapped);

    private static bool EssayerInterdire(string dossier)
    {
        try
        {
            using var identiteWindows = WindowsIdentity.GetCurrent();
            var identite = identiteWindows.User;
            if (identite is null)
            {
                return false;
            }

            var info = new DirectoryInfo(dossier);
            var securite = info.GetAccessControl();
            securite.AddAccessRule(new FileSystemAccessRule(
                identite,
                FileSystemRights.ListDirectory | FileSystemRights.ReadData,
                AccessControlType.Deny));
            info.SetAccessControl(securite);
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or InvalidOperationException or PlatformNotSupportedException)
        {
            return false;
        }
    }

    private static void RestaurerAcces(string dossier)
    {
        using var identiteWindows = WindowsIdentity.GetCurrent();
        var identite = identiteWindows.User;
        if (identite is null)
        {
            return;
        }

        var info = new DirectoryInfo(dossier);
        var securite = info.GetAccessControl();
        securite.PurgeAccessRules(identite);
        info.SetAccessControl(securite);
    }
}
