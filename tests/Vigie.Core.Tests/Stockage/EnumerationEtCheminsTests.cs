using System.Security.AccessControl;
using System.Security.Principal;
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

        var cible = Path.Combine(dossier.Racine, "cible-lien");
        Directory.CreateDirectory(cible);
        var tmpCible = Path.Combine(cible, "ailleurs.vigie-tmp");
        File.WriteAllText(tmpCible, "tmp");
        var lien = Path.Combine(dossier.Racine, "lien-temp");
        var lienCree = false;
        try
        {
            Directory.CreateSymbolicLink(lien, cible);
            lienCree = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Sans droit de créer un lien, le reste du test reste valable.
        }

        dossier.Ouvrir();
        Assert.False(File.Exists(temporaire));
        if (lienCree)
        {
            Assert.True(File.Exists(tmpCible));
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
