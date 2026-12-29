using System.Security.AccessControl;
using System.Security.Principal;
using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Stockage;

public sealed class VerrouEtatTests
{
    [Fact]
    public void Nom_reste_stable_et_global()
    {
        using var dossier = new DossierEssai();
        var nom = VerrouEtat.Nom(dossier.Racine);
        Assert.Equal(nom, VerrouEtat.Nom(dossier.Racine));
        Assert.StartsWith(@"Global\Vigie.Etat.", nom, StringComparison.Ordinal);
        Assert.Equal(@"Global\Vigie.Etat.".Length + 16, nom.Length);
        Assert.NotEqual(nom, VerrouEtat.Nom(dossier.Racine + "-autre"));
    }

    [Fact]
    public void Prendre_avec_acl_puis_reprise_sequentielle()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();

        using (var premier = VerrouEtat.Prendre(dossier.Racine, magasin.Journal))
        {
            Assert.NotNull(premier);
        }

        using var second = VerrouEtat.Prendre(dossier.Racine, magasin.Journal);
        Assert.NotNull(second);

        using var mutex = MutexAcl.OpenExisting(
            VerrouEtat.Nom(dossier.Racine),
            MutexRights.ReadPermissions | MutexRights.Synchronize);
        var securite = mutex.GetAccessControl();
        var systeme = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var administrateurs = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var regles = securite.GetAccessRules(true, true, typeof(SecurityIdentifier))
            .Cast<MutexAccessRule>()
            .Where(r => r.AccessControlType == AccessControlType.Allow)
            .ToArray();
        Assert.Contains(regles, r => systeme.Equals(r.IdentityReference) && r.MutexRights.HasFlag(MutexRights.FullControl));
        Assert.Contains(regles, r => administrateurs.Equals(r.IdentityReference) && r.MutexRights.HasFlag(MutexRights.FullControl));
    }

    [Fact]
    public void Prendre_attend_la_liberation_en_cas_de_contention()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        using var tenu = VerrouEtat.Prendre(dossier.Racine, magasin.Journal);
        Assert.NotNull(tenu);

        var debut = DateTime.UtcNow;
        var obtenu = false;
        var fil = new Thread(() =>
        {
            using var second = VerrouEtat.Prendre(dossier.Racine, magasin.Journal);
            obtenu = second is not null;
        });
        fil.Start();
        Thread.Sleep(300);
        tenu!.Dispose();
        Assert.True(fil.Join(TimeSpan.FromSeconds(5)));
        Assert.True(obtenu);
        Assert.True(DateTime.UtcNow - debut >= TimeSpan.FromMilliseconds(250));
    }

    [Fact]
    public void Prendre_rouvre_un_mutex_existant_sans_le_recreer()
    {
        using var dossier = new DossierEssai();
        var magasin = dossier.Ouvrir();
        var nom = VerrouEtat.Nom(dossier.Racine);
        using var existant = new Mutex(initiallyOwned: false, nom);
        using var verrou = VerrouEtat.Prendre(dossier.Racine, magasin.Journal);
        Assert.NotNull(verrou);
        Assert.Equal(nom, VerrouEtat.Nom(dossier.Racine));
    }
}
