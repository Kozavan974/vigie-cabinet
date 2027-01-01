using Vigie.Core.Almapro;
using Vigie.Core.Stockage;

namespace Vigie.Core.Faits;

/// <summary>
/// Assemble les faits Sauvegarde à partir des lecteurs AlmaPro et des sondes.
/// </summary>
public sealed class CollecteurFaitsSauvegarde : ISourceFaitsSauvegarde
{
    private readonly LecteurFichiersAlmaPro _lecteur;
    private readonly LecteurMedicalProject _medical;
    private readonly IMetadonneesSauvegarde _metadonnees;
    private readonly IActiviteAlmaPro _activite;
    private readonly IEspaceVolume _espace;
    private readonly IDisquePhysique _disques;
    private readonly IRacinesSynchronisation _sync;
    private readonly IModuleSauvegardeAutonome _module;
    private readonly Func<EtatPoste> _lireEtat;
    private readonly Func<string> _dossierAlmapro;
    private readonly Func<string?> _dossierWindows;
    private readonly Func<string?>? _repliMyIni;
    private readonly TimeProvider _horloge;
    private readonly bool _horsPoste;

    public CollecteurFaitsSauvegarde(
        IMetadonneesSauvegarde metadonnees,
        IActiviteAlmaPro activite,
        IEspaceVolume espace,
        IDisquePhysique disques,
        IRacinesSynchronisation sync,
        IModuleSauvegardeAutonome module,
        Func<EtatPoste> lireEtat,
        Func<string> dossierAlmapro,
        TimeProvider? horloge = null,
        LecteurFichiersAlmaPro? lecteur = null,
        LecteurMedicalProject? medical = null,
        Func<string?>? dossierWindows = null,
        bool horsPoste = false,
        Func<string?>? repliMyIni = null)
    {
        _metadonnees = metadonnees;
        _activite = activite;
        _espace = espace;
        _disques = disques;
        _sync = sync;
        _module = module;
        _lireEtat = lireEtat;
        _dossierAlmapro = dossierAlmapro;
        _horloge = horloge ?? TimeProvider.System;
        _lecteur = lecteur ?? new LecteurFichiersAlmaPro();
        _medical = medical ?? new LecteurMedicalProject(lecteur: _lecteur);
        _dossierWindows = dossierWindows ?? (() => null);
        _horsPoste = horsPoste;
        _repliMyIni = repliMyIni;
    }

    public FaitsSauvegarde Lire()
    {
        var etat = _lireEtat();
        var maintenant = _horloge.GetUtcNow();
        var fuseau = FuseauCabinet.Resoudre(etat.Cabinet.Fuseau, _horloge);
        var local = TimeZoneInfo.ConvertTime(maintenant, fuseau);

        var medical = _medical.LireDepuisDossierWindows(_dossierWindows());
        var version = _lecteur.LireVersionSauvegarde(CheminsFaits.VersionTxt);
        _ = _lecteur.LireSauvegardeTxt(CheminsFaits.SauvegardeTxt);

        var sources = new List<SourceSauvegardeFaits>();
        var modulePresent = _module.ProgrammePresent;
        if (modulePresent || Directory.Exists(CheminsFaits.DossierSauvegardeDefaut))
        {
            AjouterSource(sources, CheminsFaits.DossierSauvegardeDefaut, "defaut");
        }

        if (!string.IsNullOrWhiteSpace(medical.CheminSauvegarde))
        {
            AjouterSource(sources, medical.CheminSauvegarde, "medical");
        }

        if (!string.IsNullOrWhiteSpace(etat.Cabinet.DossierSauvegardeAlmapro))
        {
            AjouterSource(sources, etat.Cabinet.DossierSauvegardeAlmapro, "cabinet");
        }

        DateTimeOffset? dateModule = null;
        string? versionSauvee = null;
        var versionPresent = version.EstLu;
        var dateInvalide = false;
        if (version.EstLu && version.Valeur is not null)
        {
            versionSauvee = version.Valeur.VersionAlmaPro;
            if (version.Valeur.DateSauvegarde is { } jour)
            {
                dateModule = CombinerDateHeure(jour, version.Valeur.DateModification, fuseau);
            }
            else
            {
                dateInvalide = true;
            }
        }

        MetadonneeFichierFaits? plusRecent = null;
        SourceSauvegardeFaits? sourcePlusRecent = null;
        foreach (var source in sources)
        {
            foreach (var fichier in source.Fichiers)
            {
                if (plusRecent is null || fichier.DateModification > plusRecent.DateModification)
                {
                    plusRecent = fichier;
                    sourcePlusRecent = source;
                }
            }
        }

        DateTimeOffset? dateFichier = plusRecent is null
            ? null
            : VersCabinet(plusRecent.DateModification, fuseau);

        DateTimeOffset? derniere = dateModule;
        long? taille = plusRecent?.Taille;
        string? cheminDerniere = sourcePlusRecent?.Chemin;
        if (dateFichier is { } df && (derniere is null || df > derniere))
        {
            derniere = df;
            taille = plusRecent!.Taille;
            cheminDerniere = sourcePlusRecent!.Chemin;
        }
        else if (dateModule is not null && (dateFichier is null || dateModule >= dateFichier))
        {
            derniere = dateModule;
            if (plusRecent is null)
            {
                taille = null;
            }
        }

        var aucunFichier = sources.Count == 0 || sources.TrueForAll(s => s.Fichiers.Count == 0);
        var detectes = new List<string>();
        AjouterDetecte(detectes, CheminsFaits.DossierSauvegardeDefaut);
        if (!string.IsNullOrWhiteSpace(medical.CheminSauvegarde))
        {
            AjouterDetecte(detectes, medical.CheminSauvegarde);
        }

        if (!string.IsNullOrWhiteSpace(etat.Cabinet.DossierSauvegardeAlmapro))
        {
            AjouterDetecte(detectes, etat.Cabinet.DossierSauvegardeAlmapro);
        }

        foreach (var source in sources)
        {
            if (source.Acces == AccesDossier.Accessible || source.Fichiers.Count > 0)
            {
                AjouterDetecte(detectes, source.Chemin);
            }
        }

        var cheminEspace = cheminDerniere
            ?? sources.Find(s => s.Acces == AccesDossier.Accessible)?.Chemin;
        long? libre = cheminEspace is null ? null : _espace.LibreOctets(cheminEspace);

        string? datadir = null;
        string? noteMyIni = null;
        IReadOnlyList<int>? disquesDonnees = null;
        var dossierAlma = _dossierAlmapro();
        var uninstall = Path.Combine(dossierAlma, "uninstall.ini");
        var lectureUninstall = _lecteur.LireUninstall(uninstall, dossierAlma);
        string? myIni = null;
        if (lectureUninstall.EstLu && lectureUninstall.Valeur is not null)
        {
            foreach (var candidat in lectureUninstall.Valeur.CheminsMyIni)
            {
                if (MyIniLisible(candidat))
                {
                    myIni = candidat;
                    break;
                }
            }
        }

        if (myIni is null)
        {
            var repli = _repliMyIni?.Invoke();
            if (MyIniLisible(repli))
            {
                myIni = repli;
            }
        }

        if (myIni is null)
        {
            noteMyIni = "chemin my.ini absent des lignes N0";
        }
        else
        {
            var lectureMy = _lecteur.LireMyIni(myIni);
            if (lectureMy.EstLu && !string.IsNullOrWhiteSpace(lectureMy.Valeur?.DataDir))
            {
                datadir = lectureMy.Valeur.DataDir;
                disquesDonnees = _disques.Numeros(datadir);
            }
            else
            {
                noteMyIni = "datadir illisible";
            }
        }

        IReadOnlyList<int>? disquesSvg = cheminEspace is null ? null : _disques.Numeros(cheminEspace);
        string? cloud = null;
        foreach (var source in sources)
        {
            var service = _sync.ServicePour(source.Chemin);
            if (!string.IsNullOrWhiteSpace(service))
            {
                cloud = service;
                break;
            }
        }

        var joursDepuis = 0;
        var joursCalendaires = 0;
        if (derniere is { } d)
        {
            var jourSvg = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(d, fuseau).DateTime);
            var jourNow = DateOnly.FromDateTime(local.DateTime);
            joursDepuis = _activite.CompterJoursOuverture(jourSvg, jourNow);
            joursCalendaires = Math.Max(0, jourNow.DayNumber - jourSvg.DayNumber);
        }

        return new FaitsSauvegarde
        {
            Maintenant = maintenant,
            FuseauId = fuseau.Id,
            SeuilSurveillerJours = etat.Cabinet.AncienneteSauvegardeJours.Surveiller,
            SeuilProblemeJours = etat.Cabinet.AncienneteSauvegardeJours.Probleme,
            DateDerniereSauvegarde = derniere,
            TailleDerniereSauvegarde = taille,
            CheminDerniereSauvegarde = cheminDerniere,
            VersionAlmaproSauvegarde = versionSauvee,
            VersionAlmaproServeur = medical.Version,
            VersionTxtPresent = versionPresent,
            VersionTxtDateInvalide = dateInvalide,
            SourcesAnnoncees = sources,
            DossiersDetectes = detectes,
            AucunFichierSauvegarde = aucunFichier,
            DebutHistoriqueActivite = _activite.DebutHistorique,
            JoursOuvertureObserves = _activite.JoursOuvertureObserves,
            JoursOuvertureDepuisSauvegarde = joursDepuis,
            JoursCalendairesDepuisSauvegarde = joursCalendaires,
            EspaceLibreOctets = libre,
            DisquesSauvegarde = disquesSvg,
            DisquesDonnees = disquesDonnees,
            Datadir = datadir,
            NoteMyIni = noteMyIni,
            ServiceCloud = cloud,
            ModulePresent = modulePresent,
            ModuleProcessus = _module.ProcessusEnCours,
            ModuleInscritDemarrage = _module.InscritDemarrage,
            SessionInteractiveOuverte = _module.SessionInteractiveOuverte,
            HorsPoste = _horsPoste,
        };
    }

    private void AjouterDetecte(List<string> detectes, string chemin)
    {
        try
        {
            if (!Directory.Exists(chemin))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        var affiche = _horsPoste ? CheminsFaits.AbregerUsers(chemin) : chemin;
        foreach (var existant in detectes)
        {
            if (string.Equals(existant, affiche, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        detectes.Add(affiche);
    }

    private void AjouterSource(List<SourceSauvegardeFaits> sources, string chemin, string origine)
    {
        foreach (var existante in sources)
        {
            if (string.Equals(existante.Chemin, chemin, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        var acces = _metadonnees.Acces(chemin);
        IReadOnlyList<MetadonneeFichierFaits> fichiers = [];
        if (acces == AccesDossier.Accessible)
        {
            fichiers = _metadonnees.Lister(chemin);
        }

        sources.Add(new SourceSauvegardeFaits
        {
            Chemin = chemin,
            Origine = origine,
            Acces = acces,
            EstUnc = CheminsFaits.EstUnc(chemin),
            Fichiers = fichiers,
        });
    }

    private static DateTimeOffset CombinerDateHeure(DateTime jour, DateTime modification, TimeZoneInfo fuseau)
    {
        var locale = modification.Kind == DateTimeKind.Utc
            ? TimeZoneInfo.ConvertTimeFromUtc(modification, fuseau)
            : modification.Kind == DateTimeKind.Local
                ? TimeZoneInfo.ConvertTime(modification, TimeZoneInfo.Local, fuseau)
                : modification;
        var combine = new DateTime(
            jour.Year,
            jour.Month,
            jour.Day,
            locale.Hour,
            locale.Minute,
            locale.Second,
            DateTimeKind.Unspecified);
        return new DateTimeOffset(combine, fuseau.GetUtcOffset(combine));
    }

    private bool MyIniLisible(string? chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin) || !File.Exists(chemin))
        {
            return false;
        }

        return _lecteur.LireMyIni(chemin).EstLu;
    }

    private static DateTimeOffset VersCabinet(DateTime modification, TimeZoneInfo fuseau)
    {
        var locale = modification.Kind == DateTimeKind.Utc
            ? TimeZoneInfo.ConvertTimeFromUtc(modification, fuseau)
            : modification.Kind == DateTimeKind.Local
                ? TimeZoneInfo.ConvertTime(modification, TimeZoneInfo.Local, fuseau)
                : DateTime.SpecifyKind(modification, DateTimeKind.Unspecified);
        var unspecified = DateTime.SpecifyKind(locale, DateTimeKind.Unspecified);
        return new DateTimeOffset(unspecified, fuseau.GetUtcOffset(unspecified));
    }

}
