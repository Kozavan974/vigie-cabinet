using Vigie.Core.Budget;
using Vigie.Core.Stockage;
using Vigie.Service;
using Vigie.Service.Budget;

namespace Vigie.Service.Tests;

internal sealed class DossierEssai : IDisposable
{
    public DossierEssai()
    {
        Racine = Path.Combine(Path.GetTempPath(), "Vigie-service-essai-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Racine);
    }

    public string Racine { get; }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Racine))
            {
                foreach (var fichier in Directory.EnumerateFiles(Racine, "*", SearchOption.AllDirectories))
                {
                    File.SetAttributes(fichier, FileAttributes.Normal);
                }

                Directory.Delete(Racine, recursive: true);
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

internal sealed class LecteurFixe : ILecteurDemarrage
{
    public LecteurFixe(TypeDemarrage type) => Type = type;

    public TypeDemarrage Type { get; set; }

    public bool Lever { get; set; }

    public TypeDemarrage Lire()
    {
        if (Lever)
        {
            throw new InvalidOperationException("journal");
        }

        return Type;
    }
}

internal sealed class CapacitesFixes : ICapacitesVeille
{
    public CapacitesFixes(bool moderne) => Moderne = moderne;

    public bool Moderne { get; set; }

    public bool Lever { get; set; }

    public bool EstVeilleModerne()
    {
        if (Lever)
        {
            throw new InvalidOperationException("aoac");
        }

        return Moderne;
    }
}

internal sealed class SondeBudgetCalme : ISondeMetriquesBudget
{
    public FaitsBudget Lire() => new(
        DateTimeOffset.Now,
        new FaitsProcessusBudget(
            1,
            8 * 1_048_576,
            8 * 1_048_576,
            8 * 1_048_576,
            TimeSpan.Zero,
            MethodeMemoireBudget.PrivateWorkingSet,
            true),
        icone: null,
        iconePresente: false,
        disqueDonneesOctets: 1_048_576,
        processeursLogiques: 2);
}

internal static class FabriqueService
{
    public static CoordinateurService Creer(
        string racine,
        TimeSpan? delai = null,
        ILecteurDemarrage? lecteur = null,
        ICapacitesVeille? capacites = null,
        ObservateurAlimentation? observateur = null)
    {
        var lecteurEffectif = lecteur ?? new LecteurFixe(TypeDemarrage.Complet);
        var observateurEffectif = observateur ?? new ObservateurAlimentation(lecteurEffectif);
        return new CoordinateurService(
            racine,
            TimeProvider.System,
            delai ?? TimeSpan.Zero,
            lecteurEffectif,
            capacites ?? new CapacitesFixes(false),
            observateurEffectif,
            sondeBudget: new SondeBudgetCalme(),
            controles: []);
    }

    public static IReadOnlyList<LigneHistorique> Historique(string racine)
    {
        var magasin = MagasinVigie.Ouvrir(racine);
        return magasin.LireHistorique();
    }
}
