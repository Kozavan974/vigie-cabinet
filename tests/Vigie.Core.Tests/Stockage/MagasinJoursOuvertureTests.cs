using Vigie.Core.Budget;
using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Stockage;

public sealed class MagasinJoursOuvertureTests
{
    [Fact]
    public void Fichier_borne_et_compte_dans_le_budget()
    {
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-jours-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(racine);
        try
        {
            var journal = new JournalTechnique(
                Path.Combine(racine, "journaux"),
                LimitesStockage.Production,
                TimeProvider.System);
            var magasin = new MagasinJoursOuverture(racine, journal);
            var jour = new DateOnly(2026, 12, 1);
            magasin.AjouterSecondes(jour, 600);
            Assert.Equal(1, magasin.JoursOuvertureObserves);
            Assert.True(File.Exists(Path.Combine(racine, MagasinJoursOuverture.NomFichier)));
            Assert.True(MesureDonnees.Mesurer(racine) > 0);
            Assert.Equal(104_857_600, LimitesStockage.PlafondDonneesOctets);

            for (var i = 0; i < 400; i++)
            {
                magasin.AjouterSecondes(jour.AddDays(i), 600);
            }

            Assert.True(magasin.JoursOuvertureObserves <= MagasinJoursOuverture.JoursMax);
        }
        finally
        {
            try
            {
                Directory.Delete(racine, recursive: true);
            }
            catch (Exception)
            {
            }
        }
    }
}
