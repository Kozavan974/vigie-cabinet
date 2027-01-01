using Vigie.Core.Faits;

namespace Vigie.Checks.Tests;

internal static class FaitsEssai
{
    public static FaitsSauvegarde Base(
        DateTimeOffset? date = null,
        long? taille = 1_000_000,
        int joursOuverture = 2,
        int joursCalendaires = 2,
        int joursObserves = 20,
        DateOnly? debut = null,
        bool aucunFichier = false,
        bool versionTxt = false,
        long? libre = 10_000_000,
        AccesDossier acces = AccesDossier.Accessible,
        bool unc = false,
        IReadOnlyList<int>? disquesSvg = null,
        IReadOnlyList<int>? disquesDonnees = null,
        bool disquesDonneesInconnus = false,
        string? cloud = null,
        string? noteMyIni = null,
        bool modulePresent = true,
        bool moduleProcessus = true,
        bool inscrit = true,
        bool session = true,
        bool horsPoste = false,
        IReadOnlyList<SourceSauvegardeFaits>? sources = null)
    {
        var maintenant = new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.FromHours(4));
        var source = new SourceSauvegardeFaits
        {
            Chemin = unc ? @"\\NAS\sauvegardes" : @"D:\Sauvegardes",
            Origine = "cabinet",
            Acces = acces,
            EstUnc = unc,
            Fichiers = aucunFichier
                ? []
                :
                [
                    new MetadonneeFichierFaits
                    {
                        Nom = "svg.bin",
                        Chemin = @"D:\Sauvegardes\svg.bin",
                        DateModification = (date ?? maintenant.AddDays(-joursCalendaires)).DateTime,
                        Taille = taille ?? 0,
                    },
                ],
        };

        return new FaitsSauvegarde
        {
            Maintenant = maintenant,
            FuseauId = TimeZoneInfo.Local.Id,
            SeuilSurveillerJours = 1,
            SeuilProblemeJours = 3,
            DateDerniereSauvegarde = date ?? (aucunFichier && !versionTxt ? null : maintenant.AddDays(-joursCalendaires)),
            TailleDerniereSauvegarde = taille,
            CheminDerniereSauvegarde = source.Chemin,
            VersionTxtPresent = versionTxt,
            SourcesAnnoncees = sources ?? [source],
            DossiersDetectes = aucunFichier ? [] : [source.Chemin],
            AucunFichierSauvegarde = aucunFichier,
            DebutHistoriqueActivite = debut ?? DateOnly.FromDateTime(maintenant.DateTime).AddDays(-30),
            JoursOuvertureObserves = joursObserves,
            JoursOuvertureDepuisSauvegarde = joursOuverture,
            JoursCalendairesDepuisSauvegarde = joursCalendaires,
            EspaceLibreOctets = libre,
            DisquesSauvegarde = disquesSvg ?? [1],
            DisquesDonnees = disquesDonneesInconnus ? null : disquesDonnees ?? [0],
            Datadir = @"C:\MySQL\data",
            NoteMyIni = noteMyIni,
            ServiceCloud = cloud,
            ModulePresent = modulePresent,
            ModuleProcessus = moduleProcessus,
            ModuleInscritDemarrage = inscrit,
            SessionInteractiveOuverte = session,
            HorsPoste = horsPoste,
        };
    }
}
