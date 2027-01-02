using System.Security.Cryptography.X509Certificates;
using Vigie.Checks;
using Vigie.Core;
using Vigie.Core.Budget;
using Vigie.Core.Faits;
using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Vigie.Service.Budget;
using Vigie.Service.Calme;
using Vigie.Service.Canal;
using Vigie.Service.Controles;
using Vigie.Service.Faits;
using Vigie.Service.Installation;
using Vigie.Service.Reseau;

namespace Vigie.Service;

/// <summary>
/// Ouverture du stockage, marqueur d’arrêt, historique de démarrage et délai
/// avant tout travail lourd.
/// </summary>
public sealed class CoordinateurService : IDisposable
{
    public static readonly TimeSpan DelaiTravailLourdProduction = TimeSpan.FromMinutes(2);

    private readonly string _racine;
    private readonly TimeProvider _horloge;
    private readonly TimeSpan _delaiTravailLourd;
    private readonly ILecteurDemarrage _lecteurDemarrage;
    private readonly ICapacitesVeille _capacitesVeille;
    private readonly ObservateurAlimentation _observateur;
    private readonly ISondeMetriquesBudget? _sondeBudget;
    private readonly TimeSpan _intervalleBudget;
    private readonly object _verrou = new();
    private CancellationTokenSource? _annulationDelai;
    private Task? _tacheDelai;
    private IGestionnairePareFeu? _pareFeu;
    private FenetreAppairageService? _fenetreAppairage;
    private MagasinClesCng? _magasinCles;
    private AutoriteCabinet? _autorite;
    private HubPresence? _hub;
    private ServeurTcpCabinet? _serveurTcp;
    private EcouteDecouverte? _ecouteUdp;
    private ClientPresence? _clientPresence;
    private VerificationInstallation? _verification;
    private CancellationTokenSource? _annulationVerification;
    private Task? _tacheVerification;
    private CollecteurBudget? _collecteurBudget;
    private readonly IInactiviteSessions? _inactivite;
    private readonly IOccupationProcesseur? _processeur;
    private readonly IPleinEcran? _pleinEcran;
    private readonly IAlimentationSecteur? _alimentation;
    private readonly IReadOnlyList<IControle>? _controles;
    private readonly PontSessionsTenu _pontSessions;
    private ServeurCanal? _canal;
    private readonly ILecteurSessionInteractive _sessions;
    private PlanificateurControles? _planificateur;
    private SondeProcesseurWindows? _sondeProcesseur;
    private ObservateurActiviteAlmaPro? _observateurActivite;
    private MagasinJoursOuverture? _joursOuverture;
    private bool _demarre;
    private bool _dispose;

    public CoordinateurService(
        string racine,
        TimeProvider horloge,
        TimeSpan delaiTravailLourd,
        ILecteurDemarrage lecteurDemarrage,
        ICapacitesVeille capacitesVeille,
        ObservateurAlimentation observateur,
        VerificationInstallation? verification = null,
        ISondeMetriquesBudget? sondeBudget = null,
        TimeSpan? intervalleBudget = null,
        IInactiviteSessions? inactivite = null,
        IOccupationProcesseur? processeur = null,
        IPleinEcran? pleinEcran = null,
        IAlimentationSecteur? alimentation = null,
        IReadOnlyList<IControle>? controles = null,
        ILecteurSessionInteractive? sessions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(racine);
        _racine = racine;
        _horloge = horloge ?? TimeProvider.System;
        _delaiTravailLourd = delaiTravailLourd < TimeSpan.Zero ? TimeSpan.Zero : delaiTravailLourd;
        _lecteurDemarrage = lecteurDemarrage;
        _capacitesVeille = capacitesVeille;
        _observateur = observateur;
        _verification = verification;
        _sondeBudget = sondeBudget;
        _intervalleBudget = intervalleBudget ?? LimitesBudget.IntervalleService;
        _inactivite = inactivite;
        _processeur = processeur;
        _pleinEcran = pleinEcran;
        _alimentation = alimentation;
        _controles = controles;
        _sessions = sessions ?? new LecteurSessionInteractiveWindows();
        _pontSessions = new PontSessionsTenu(_sessions);
    }

    public MagasinVigie? Magasin { get; private set; }

    public bool TravailLourdAutorise { get; private set; }

    public bool VeilleModerne { get; private set; }

    public TypeDemarrage TypeDemarrageAuLancement { get; private set; } = TypeDemarrage.Inconnu;

    public ObservateurAlimentation Observateur => _observateur;

    public PlanificateurControles? Planificateur => _planificateur;

    public void BrancherCanal(ServeurCanal canal)
    {
        ArgumentNullException.ThrowIfNull(canal);
        _canal = canal;
        _pontSessions.Brancher(new PontSessionsCanal(canal, _sessions));
    }

    public ISourcePresenceLocale? Presence { get; private set; }

    public TimeProvider Horloge => _horloge;

    public ReleveBudget? DernierReleveBudget => _collecteurBudget?.DernierReleve;

    public void Demarrer()
    {
        lock (_verrou)
        {
            if (_demarre)
            {
                return;
            }

            _demarre = true;
        }

        try
        {
            Magasin = MagasinVigie.Ouvrir(_racine, horloge: _horloge);
            TypeDemarrageAuLancement = LireTypeDemarrage();
            VeilleModerne = LireVeilleModerne();
            _observateur.SignalerDemarrage(TypeDemarrageAuLancement);
            NoterDemarrage();
            MarquerEnCours();
            if (!PrioriteBasse.DerniereApplicationReussie)
            {
                Magasin.Journal.Noter("Priorite basse incomplete.");
            }

            Magasin.Journal.Noter(
                VeilleModerne
                    ? "Veille moderne detectee."
                    : "Veille moderne non detectee.");
            RestaurerFenetreAppairage();
            DemarrerReseau();
            ExecuterVerificationInstallation();
            DemarrerVerificationQuotidienne();
            DemarrerDelai();
            DemarrerCollecteurBudget();
            DemarrerPlanificateur();
        }
        catch (Exception)
        {
            Magasin?.Journal.Noter("Demarrage du service incomplet.");
        }
    }

    public void MarquerArretPropre()
    {
        lock (_verrou)
        {
            _annulationDelai?.Cancel();
            _annulationVerification?.Cancel();
            TravailLourdAutorise = false;
            _planificateur?.Dispose();
            _planificateur = null;
            _observateurActivite?.Dispose();
            _observateurActivite = null;
        }

        try
        {
            if (Magasin is null)
            {
                return;
            }

            Magasin.MettreAJourEtat(etat =>
            {
                etat.Service ??= new ServiceEtat();
                etat.Service.ArretPropre = true;
            });
        }
        catch (Exception)
        {
            Magasin?.Journal.Noter("Marqueur d'arret propre non ecrit.");
        }
    }

    public void Dispose()
    {
        if (_dispose)
        {
            return;
        }

        _dispose = true;
        _annulationDelai?.Cancel();
        _annulationDelai?.Dispose();
        _annulationVerification?.Cancel();
        _annulationVerification?.Dispose();
        _collecteurBudget?.Dispose();
        _planificateur?.Dispose();
        _observateurActivite?.Dispose();
        _sondeProcesseur?.Dispose();
        try
        {
            _clientPresence?.Dispose();
            _serveurTcp?.Dispose();
            _ecouteUdp?.Dispose();
            _hub?.Dispose();
            _magasinCles?.Dispose();
        }
        catch (Exception)
        {
            Magasin?.Journal.Noter("Arret reseau incomplet.");
        }

        try
        {
            _pareFeu?.RetirerRegleAppairage();
        }
        catch (Exception)
        {
            Magasin?.Journal.Noter("Regle d'appairage non retiree a l'arret.");
        }
    }

    private void RestaurerFenetreAppairage()
    {
        if (Magasin is null)
        {
            return;
        }

        try
        {
            _pareFeu = new GestionnairePareFeuWindows();
            _fenetreAppairage = new FenetreAppairageService(Magasin, _pareFeu, _horloge);
            _fenetreAppairage.RestaurerApresDemarrage();
        }
        catch (Exception)
        {
            Magasin.Journal.Noter("Restauration de la fenetre d'appairage incomplete.");
        }
    }

    private void DemarrerReseau()
    {
        if (Magasin is null || _pareFeu is null || _fenetreAppairage is null)
        {
            return;
        }

        try
        {
            var role = Magasin.Etat.Role;
            _magasinCles = new MagasinClesCng();
            _autorite = new AutoriteCabinet(Magasin.DossierAutorite, _magasinCles, _horloge);

            if (role == "serveur" && _autorite.Existe)
            {
                var nomPoste = string.IsNullOrWhiteSpace(Magasin.Etat.NomPoste)
                    ? Environment.MachineName
                    : Magasin.Etat.NomPoste;
                _hub = new HubPresence(
                    _horloge,
                    nomPoste,
                    Environment.MachineName,
                    lireFuseauCabinet: () => Magasin.Etat.Cabinet.Fuseau);
                Presence = _hub;
                var options = new OptionsReseauCabinet
                {
                    Magasin = Magasin,
                    Autorite = _autorite,
                    Fenetre = _fenetreAppairage,
                    PareFeu = _pareFeu,
                    MagasinCles = _magasinCles,
                    Horloge = _horloge,
                    Hub = _hub,
                    Noter = message => Magasin.Journal.Noter(message),
                };
                _serveurTcp = new ServeurTcpCabinet(options);
                _serveurTcp.Demarrer();
                _ecouteUdp = new EcouteDecouverte(options.PortUdp, Environment.MachineName);
                _ecouteUdp.Demarrer();
                return;
            }

            if (role is "posteCabinet" or "posteADistance"
                && Magasin.Etat.Appairage.Relie
                && EssayerChargerCertificatsClient(out var certPoste, out var certAutorite))
            {
                _clientPresence = new ClientPresence(
                    Magasin,
                    certPoste,
                    certAutorite,
                    _horloge,
                    _observateur);
                _clientPresence.Demarrer();
                Presence = _clientPresence;
            }
        }
        catch (Exception)
        {
            Magasin.Journal.Noter("Demarrage reseau incomplete.");
        }
    }

    private bool EssayerChargerCertificatsClient(out X509Certificate2 certPoste, out X509Certificate2 certAutorite)
    {
        certPoste = null!;
        certAutorite = null!;
        if (Magasin is null || _autorite is null || _magasinCles is null)
        {
            return false;
        }

        try
        {
            var charge = ClientTcpCabinet.ChargerCertificatPoste(Magasin.DossierAutorite, _magasinCles);
            if (charge is null)
            {
                return false;
            }

            certPoste = charge;
            certAutorite = _autorite.ChargerAutorite();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private void NoterDemarrage()
    {
        if (Magasin is null)
        {
            return;
        }

        var premier = Magasin.Etat.Service is null;
        var arretInattendu = Magasin.Etat.Service is { ArretPropre: false };
        var nom = string.IsNullOrWhiteSpace(Magasin.Etat.NomPoste)
            ? Environment.MachineName
            : Magasin.Etat.NomPoste;
        if (string.IsNullOrWhiteSpace(nom))
        {
            nom = "poste";
        }

        Magasin.AjouterHistorique(new LigneHistorique
        {
            Heure = _horloge.GetLocalNow(),
            NomPoste = nom,
            Genre = "service",
            Action = "service.demarrage",
            Resultat = arretInattendu ? "echec" : "fait",
            Raison = premier ? "premierDemarrage" : arretInattendu ? "arretInattendu" : null,
        });

        if (arretInattendu)
        {
            Magasin.Journal.Noter("Redemarrage apres un arret inattendu.");
        }
    }

    private void MarquerEnCours()
    {
        if (Magasin is null)
        {
            return;
        }

        Magasin.MettreAJourEtat(etat =>
        {
            etat.Service = new ServiceEtat { ArretPropre = false };
        });
    }

    private TypeDemarrage LireTypeDemarrage()
    {
        try
        {
            return _lecteurDemarrage.Lire();
        }
        catch (Exception)
        {
            Magasin?.Journal.Noter("Type de demarrage illisible.");
            return TypeDemarrage.Inconnu;
        }
    }

    private bool LireVeilleModerne()
    {
        try
        {
            return _capacitesVeille.EstVeilleModerne();
        }
        catch (Exception)
        {
            Magasin?.Journal.Noter("Capacite de veille illisible.");
            return false;
        }
    }

    private void ExecuterVerificationInstallation()
    {
        if (Magasin is null)
        {
            return;
        }

        if (_verification is null
            && !string.Equals(_racine, MagasinVigie.RacineParDefaut, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            _verification ??= CreerVerificationProduction();
            var resultat = _verification.Executer(Magasin.Etat);
            _verification.Consigner(Magasin, resultat);
        }
        catch (Exception)
        {
            Magasin.Journal.Noter("Verification d'installation incomplete.");
        }
    }

    private VerificationInstallation CreerVerificationProduction()
    {
        return new VerificationInstallation(
            new GestionnaireServiceWindows(),
            new GestionnaireAclWindows(),
            new SignatureProgrammesWindows(),
            _pareFeu ?? new GestionnairePareFeuWindows(),
            new SondeEcoutePorts(),
            new InscriptionIconeSessionWindows(),
            new SondeCanalNomme(),
            _horloge,
            IdentiteFabricationVigie.Production.EstVersionDeTest,
            LimitesInstallation.DossierProgrammeParDefaut,
            _racine,
            TimeSpan.FromSeconds(15));
    }

    private void DemarrerVerificationQuotidienne()
    {
        if (_verification is null
            && !string.Equals(_racine, MagasinVigie.RacineParDefaut, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _annulationVerification = new CancellationTokenSource();
        _tacheVerification = BoucleVerificationAsync(_annulationVerification.Token);
    }

    private async Task BoucleVerificationAsync(CancellationToken jeton)
    {
        try
        {
            while (!jeton.IsCancellationRequested)
            {
                await Task.Delay(LimitesInstallation.IntervalleVerification, _horloge, jeton).ConfigureAwait(false);
                if (!jeton.IsCancellationRequested)
                {
                    ExecuterVerificationInstallation();
                }
            }
        }
        catch (OperationCanceledException) when (jeton.IsCancellationRequested)
        {
        }
    }

    private void DemarrerCollecteurBudget()
    {
        if (Magasin is null)
        {
            return;
        }

        try
        {
            var sonde = _sondeBudget ?? new SondeMetriquesWindows(_racine, _horloge);
            _collecteurBudget = new CollecteurBudget(
                sonde,
                Magasin,
                _horloge,
                _delaiTravailLourd,
                _intervalleBudget);
            _collecteurBudget.Demarrer();
        }
        catch (Exception)
        {
            Magasin.Journal.Noter("Collecteur budget non demarre.");
        }
    }

    private void DemarrerPlanificateur()
    {
        if (Magasin is null)
        {
            return;
        }

        try
        {
            IOccupationProcesseur processeur;
            if (_processeur is not null)
            {
                processeur = _processeur;
            }
            else
            {
                _sondeProcesseur = new SondeProcesseurWindows(_horloge);
                _sondeProcesseur.Demarrer();
                processeur = _sondeProcesseur;
            }

            var inactivite = _inactivite ?? new InactiviteDepuisPont(_pontSessions);
            var pleinEcran = _pleinEcran ?? new PleinEcranDepuisPont(_pontSessions);
            var alimentation = _alimentation ?? new SondeAlimentationWindows();
            var calme = new DetecteurCalme(inactivite, processeur, pleinEcran, alimentation);
            var controles = _controles ?? CreerControlesSauvegarde();
            _planificateur = new PlanificateurControles(
                Magasin,
                calme,
                _horloge,
                _delaiTravailLourd,
                () => TravailLourdAutorise,
                LireContexteExecution,
                controles);
            _planificateur.Demarrer();
        }
        catch (Exception)
        {
            Magasin.Journal.Noter("Planificateur de controles non demarre.");
        }
    }

    private IReadOnlyList<IControle> CreerControlesSauvegarde()
    {
        _joursOuverture = new MagasinJoursOuverture(_racine, Magasin!.Journal);
        _observateurActivite = new ObservateurActiviteAlmaPro(
            _joursOuverture,
            _horloge,
            () => Magasin?.Etat.Cabinet.Fuseau ?? TimeZoneInfo.Local.Id,
            () => Magasin);
        _observateurActivite.Demarrer();

        var module = new ModuleSauvegardeAutonomeWindows(_sessions);
        var mysql = new ServiceMysqlWindows();
        var collecteur = new CollecteurFaitsSauvegarde(
            new MetadonneesSauvegardeLecteur(),
            new ActiviteAlmaProDepuisMagasin(_joursOuverture),
            new EspaceVolumeWindows(),
            new DisquePhysiqueWindows(),
            new RacinesSynchronisationWindows(),
            module,
            () => Magasin?.Etat ?? new EtatPoste(),
            DossierAlmapro.TrouverOuDefaut,
            _horloge,
            repliMyIni: () => mysql.Lire(null).CheminMyIni);
        var almapro = new CollecteurFaitsAlmaPro(
            mysql,
            new PareFeuAlmaproWindows(),
            new PartagesAlmaproWindows(),
            new DroitsNtfsWindows(),
            new DefenderDetectionsWindows(),
            new BibliothequesAlmaproWindows(),
            new CopieProfilWindows(),
            new ResolveurDossierBdmedWindows(),
            DossierAlmapro.TrouverOuDefaut,
            horloge: _horloge);
        var reseau = new CollecteurFaitsReseau(
            new CarteReseauWindows(),
            new ProfilConnexionWindows(),
            new GroupesPareFeuWindows(),
            new ServicesDecouverteWindows(),
            new SondeTcpSysteme(),
            new PresenceVigieLocale(() => Presence),
            new VirtualisationAlmaProWindows(),
            new SondeSessionControleCanal(() => _canal, () => Magasin?.Etat ?? new EtatPoste()),
            () => Magasin?.Etat ?? new EtatPoste(),
            () => _sessions.Lire().Ouverte,
            () => almapro.Lire(Cout.Leger).PortMysql,
            horloge: _horloge);
        var teleservices = new CollecteurFaitsTeleservices(
            new SondePingSysteme(),
            new SondeSntpSysteme(),
            new PareFeuSortieWindows(new CarteReseauWindows(), new ProfilConnexionWindows()),
            new CarteReseauWindows(),
            new PresenceVigieLocale(() => Presence),
            () => Magasin?.Etat ?? new EtatPoste(),
            DossierAlmapro.TrouverOuDefaut,
            memoriserDernierNtp: MemoriserDernierServeurHeureNtp,
            horloge: _horloge);
        return CatalogueControles.Creer(collecteur, almapro, reseau, teleservices);
    }

    private void MemoriserDernierServeurHeureNtp(string nom, string? version)
    {
        if (string.IsNullOrWhiteSpace(nom) || Magasin is null)
        {
            return;
        }

        var actuelNom = Magasin.Etat.DernierServeurHeureNtp;
        var actuelleVersion = Magasin.Etat.DerniereVersionAlmaproNtp;
        var nomIdentique = string.Equals(actuelNom, nom, StringComparison.Ordinal);
        var versionIdentique = string.IsNullOrWhiteSpace(version)
            || string.Equals(actuelleVersion, version, StringComparison.OrdinalIgnoreCase);
        if (nomIdentique && versionIdentique)
        {
            return;
        }

        Magasin.MettreAJourEtat(etat =>
        {
            etat.DernierServeurHeureNtp = nom;
            if (!string.IsNullOrWhiteSpace(version))
            {
                etat.DerniereVersionAlmaproNtp = version;
            }
        });
    }

    private ContexteExecution LireContexteExecution()
    {
        var role = RolePoste.PosteCabinet;
        if (Magasin is not null && NomsSchema.TryRole(Magasin.Etat.Role, out var lu))
        {
            role = lu;
        }

        var (ouverte, _) = _sessions.Lire();
        return new ContexteExecution(role, ouverte, lanceADistance: false);
    }

    private void DemarrerDelai()
    {
        _annulationDelai = new CancellationTokenSource();
        var jeton = _annulationDelai.Token;
        if (_delaiTravailLourd <= TimeSpan.Zero)
        {
            TravailLourdAutorise = true;
            return;
        }

        _tacheDelai = AttendreDelaiAsync(jeton);
    }

    private async Task AttendreDelaiAsync(CancellationToken jeton)
    {
        try
        {
            await Task.Delay(_delaiTravailLourd, _horloge, jeton).ConfigureAwait(false);
            if (!jeton.IsCancellationRequested)
            {
                TravailLourdAutorise = true;
            }
        }
        catch (OperationCanceledException) when (jeton.IsCancellationRequested)
        {
        }
    }
}
