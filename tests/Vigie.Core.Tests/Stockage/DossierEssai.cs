using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Stockage;

internal sealed class DossierEssai : IDisposable
{
    public DossierEssai()
    {
        Racine = Path.Combine(Path.GetTempPath(), "Vigie-essai-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Racine);
    }

    public string Racine { get; }

    public MagasinVigie Ouvrir(LimitesStockage? limites = null, TimeProvider? horloge = null) =>
        MagasinVigie.Ouvrir(Racine, limites, horloge);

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

internal sealed class HorlogeFixe : TimeProvider
{
    private DateTimeOffset _utc;

    public HorlogeFixe(DateTimeOffset utc) => _utc = utc.ToUniversalTime();

    public override DateTimeOffset GetUtcNow() => _utc;

    public void Avancer(TimeSpan duree) => _utc += duree;
}

internal static class FabriqueEssai
{
    public static LigneHistorique Ligne(string action = "net.set_private") =>
        new()
        {
            Heure = new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.FromHours(4)),
            NomPoste = "Accueil",
            CompteWindows = "Session",
            Genre = "reparation",
            Action = action,
            Resultat = "fait",
        };

    public static ResultatStocke Resultat(
        string code = "NET-07",
        Niveau niveau = Niveau.EnOrdre,
        DateTimeOffset? mesureLe = null) =>
        new()
        {
            Code = code,
            Niveau = niveau,
            MesureLe = mesureLe ?? new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.FromHours(4)),
            Contexte = Contexte.Service,
            NomPoste = "Accueil",
        };

    public static LimitesStockage LimitesReduites(long plafondOctets = 40_000) =>
        new()
        {
            PlafondOctets = plafondOctets,
            TailleFichierJournal = 2_000,
            PlafondJournaux = 8_000,
        };

    public static string LireJournaux(string racine)
    {
        var dossier = Path.Combine(racine, "journaux");
        if (!Directory.Exists(dossier))
        {
            return "";
        }

        return string.Join('\n', Directory.GetFiles(dossier).Select(File.ReadAllText));
    }
}
