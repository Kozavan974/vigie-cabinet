using Vigie.Core.Faits;

namespace Vigie.Core.Tests.Faits;

public sealed class ReferencesPannesConnuesTests
{
    [Fact]
    public void Ressource_embarquee_fournit_le_minimum_apcv()
    {
        var dossierVide = Path.Combine(Path.GetTempPath(), "vigie-ref-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dossierVide);
        try
        {
            var refs = ReferencesPannesConnues.Charger(dossierVide);
            Assert.Equal("4.4.0.9", refs.AlmaproMinForApCV);
            Assert.Contains("3.africa.pool.ntp.org", refs.ServeursPour("reunion"));
        }
        finally
        {
            Directory.Delete(dossierVide, recursive: true);
        }
    }

    [Fact]
    public void Fichier_externe_corrompu_replie_sur_embarque()
    {
        var dossier = Path.Combine(Path.GetTempPath(), "vigie-ref-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dossier);
        try
        {
            File.WriteAllText(Path.Combine(dossier, ReferencesPannesConnues.NomFichier), "{ ceci n'est pas du json");
            var refs = ReferencesPannesConnues.Charger(dossier);
            Assert.Equal("4.4.0.9", refs.AlmaproMinForApCV);
            Assert.NotEmpty(refs.ServeursPour("pacifique"));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }
}
