using System.Diagnostics;
using Vigie.Core.Almapro;
using Vigie.Core.Stockage;

namespace Vigie.Core.Faits;

/// <summary>
/// Assemble les faits Téléservices. Cache 20 s. Aucun champ proxy ni PSC.
/// </summary>
public sealed class CollecteurFaitsTeleservices : ISourceFaitsTeleservices
{
    private readonly ISondePing _ping;
    private readonly ISondeSntp _sntp;
    private readonly ISondePareFeuSortie _pareFeu;
    private readonly ISondeCarteReseau _cartes;
    private readonly ISondePresenceVigie _presence;
    private readonly LecteurFichiersAlmaPro _lecteur;
    private readonly LecteurMedicalProject _medical;
    private readonly ReferencesPannesConnues _references;
    private readonly Func<EtatPoste> _lireEtat;
    private readonly Func<string> _dossierAlmapro;
    private readonly Func<string?> _dossierWindows;
    private readonly Action<string, string?>? _memoriserDernierNtp;
    private readonly TimeProvider _horloge;
    private readonly object _verrou = new();
    private readonly TimeSpan _dureeCache = TimeSpan.FromSeconds(20);
    private FaitsTeleservices? _cache;
    private DateTimeOffset _cacheLe;

    public CollecteurFaitsTeleservices(
        ISondePing ping,
        ISondeSntp sntp,
        ISondePareFeuSortie pareFeu,
        ISondeCarteReseau cartes,
        ISondePresenceVigie presence,
        Func<EtatPoste> lireEtat,
        Func<string> dossierAlmapro,
        Func<string?>? dossierWindows = null,
        Action<string, string?>? memoriserDernierNtp = null,
        LecteurFichiersAlmaPro? lecteur = null,
        LecteurMedicalProject? medical = null,
        ReferencesPannesConnues? references = null,
        TimeProvider? horloge = null)
    {
        _ping = ping;
        _sntp = sntp;
        _pareFeu = pareFeu;
        _cartes = cartes;
        _presence = presence;
        _lireEtat = lireEtat;
        _dossierAlmapro = dossierAlmapro;
        _dossierWindows = dossierWindows ?? (() => null);
        _memoriserDernierNtp = memoriserDernierNtp;
        _lecteur = lecteur ?? new LecteurFichiersAlmaPro();
        _medical = medical ?? new LecteurMedicalProject(lecteur: _lecteur);
        _references = references ?? ReferencesPannesConnues.Charger();
        _horloge = horloge ?? TimeProvider.System;
    }

    public FaitsTeleservices Lire() => Lire(Cout.Leger);

    public FaitsTeleservices Lire(Cout cout)
    {
        _ = cout;
        var maintenant = _horloge.GetUtcNow();
        lock (_verrou)
        {
            if (_cache is not null && maintenant - _cacheLe < _dureeCache)
            {
                return _cache;
            }
        }

        var faits = Assembler(maintenant);
        lock (_verrou)
        {
            _cache = faits;
            _cacheLe = maintenant;
        }

        return faits;
    }

    private FaitsTeleservices Assembler(DateTimeOffset maintenant)
    {
        var etat = _lireEtat();
        var role = string.IsNullOrWhiteSpace(etat.Role) ? "posteCabinet" : etat.Role;
        var testsInternet = etat.Cabinet.TestsInternet;
        var region = AnalyseTeleservices.RegionDepuisFuseau(etat.Cabinet.Fuseau);
        var dossier = _dossierAlmapro();
        var windows = _dossierWindows();

        var almaver = _lecteur.LireAlmaver(Path.Combine(dossier, "almaver.ini"));
        var medical = _medical.LireDepuisDossierWindows(windows);
        var versionAlmaver = almaver.EstLu ? almaver.Valeur?.Version : null;
        var versionMedical = medical.FichierIllisible ? null : medical.Version;
        var versionCourante = PremierNonVide(versionAlmaver, versionMedical);
        var versionMemorisee = etat.DerniereVersionAlmaproNtp;
        var versionChangee = !string.IsNullOrWhiteSpace(versionMemorisee)
            && !string.IsNullOrWhiteSpace(versionCourante)
            && !string.Equals(versionMemorisee, versionCourante, StringComparison.OrdinalIgnoreCase);

        var config = _lecteur.LireConfigXml(Path.Combine(dossier, "config.xml"), dossier);
        var configLue = config.EstLu && config.Valeur is not null;
        var ntpServer = configLue ? config.Valeur!.NtpServer : null;
        var ntpPortTexte = configLue ? config.Valeur!.NtpPort : null;
        var portOk = AnalyseTeleservices.TryLirePortHeure(ntpPortTexte, out var ntpPort);
        MemoriserSiNonVide(ntpServer, versionCourante, etat);

        var carte = _cartes.LireRouteParDefaut();
        var carteAbsente = !carte.Trouvee || !carte.Connectee;
        var pingOk = false;
        var essais = 0;
        var lecturePareFeu = new LecturePareFeuSortie { Echouee = true };
        var sntpOk = false;
        string? conseil = null;

        if (testsInternet)
        {
            Task<(bool Ok, int Essais)>? tPing = null;
            Task<LecturePareFeuSortie>? tPareFeu = null;
            Task<bool>? tSntp = null;
            if (!carteAbsente)
            {
                tPing = Task.Run(PingInternet);
                tPareFeu = Task.Run(_pareFeu.Lire);
            }

            var serveurIndique = !string.IsNullOrWhiteSpace(ntpServer);
            if (region is not null && configLue && portOk && serveurIndique)
            {
                tSntp = Task.Run(() => _sntp.Interroger(ntpServer!.Trim(), ntpPort, AnalyseTeleservices.DelaiSntp));
            }

            var attentes = new List<Task>();
            if (tPing is not null)
            {
                attentes.Add(tPing);
            }

            if (tPareFeu is not null)
            {
                attentes.Add(tPareFeu);
            }

            if (tSntp is not null)
            {
                attentes.Add(tSntp);
            }

            if (attentes.Count > 0)
            {
                Task.WaitAll([.. attentes]);
            }

            if (tPing is not null)
            {
                var ping = tPing.Result;
                pingOk = ping.Ok;
                essais = ping.Essais;
            }

            if (tPareFeu is not null)
            {
                lecturePareFeu = tPareFeu.Result;
            }

            if (tSntp is not null)
            {
                sntpOk = tSntp.Result;
            }

            var serveurValide = serveurIndique && portOk && sntpOk;
            if (region is not null && !serveurValide)
            {
                conseil = ConseillerServeur(region);
            }
        }

        return new FaitsTeleservices
        {
            Maintenant = maintenant,
            Role = role,
            TestsInternet = testsInternet,
            CarteAbsente = carteAbsente,
            PingOk = pingOk,
            EssaisPing = essais,
            LecturePareFeuEchouee = lecturePareFeu.Echouee,
            PareFeuActif = lecturePareFeu.PareFeuActif,
            SortieBloquee = lecturePareFeu.SortieBloquee,
            ProfilPareFeu = lecturePareFeu.Profil,
            ServeurJoignable = _presence.ServeurJoignable,
            RegionFuseau = region,
            ConfigXmlLue = configLue,
            NtpServer = ntpServer,
            NtpPortTexte = ntpPortTexte,
            NtpPort = ntpPort,
            PortHeureInvalide = configLue && !portOk,
            SntpOk = sntpOk,
            DernierServeurHeureNtp = etat.DernierServeurHeureNtp,
            VersionAlmaproChangee = versionChangee,
            ServeurHeureConseille = conseil,
            VersionAlmaver = versionAlmaver,
            VersionMedicalProject = versionMedical,
            AlmaproMinForApCV = _references.AlmaproMinForApCV,
        };
    }

    private (bool Ok, int Essais) PingInternet()
    {
        var essais = 0;
        for (var i = 0; i < AnalyseTeleservices.EssaisPing; i++)
        {
            essais++;
            if (_ping.Envoyer(AnalyseTeleservices.AdressePing, AnalyseTeleservices.DelaiPing))
            {
                return (true, essais);
            }
        }

        return (false, essais);
    }

    private string? ConseillerServeur(string region)
    {
        var serveurs = _references.ServeursPour(region);
        if (serveurs.Count == 0)
        {
            return null;
        }

        using var cts = new CancellationTokenSource(AnalyseTeleservices.DelaiConseil);
        var taches = new Task<(string Nom, bool Ok, long Ms)>[serveurs.Count];
        for (var i = 0; i < serveurs.Count; i++)
        {
            var nom = serveurs[i];
            taches[i] = Task.Run(
                () =>
                {
                    var chrono = Stopwatch.StartNew();
                    var ok = !cts.IsCancellationRequested
                        && _sntp.Interroger(nom, AnalyseTeleservices.PortHeureDefaut, AnalyseTeleservices.DelaiConseil);
                    return (nom, ok, chrono.ElapsedMilliseconds);
                },
                cts.Token);
        }

        try
        {
            Task.WaitAll(taches, AnalyseTeleservices.DelaiConseil);
        }
        catch (Exception)
        {
        }

        string? meilleur = null;
        var meilleurMs = long.MaxValue;
        foreach (var tache in taches)
        {
            if (!tache.IsCompletedSuccessfully)
            {
                continue;
            }

            var lu = tache.Result;
            if (lu.Ok && lu.Ms < meilleurMs)
            {
                meilleur = lu.Nom;
                meilleurMs = lu.Ms;
            }
        }

        return meilleur;
    }

    private void MemoriserSiNonVide(string? ntpServer, string? versionCourante, EtatPoste etat)
    {
        if (string.IsNullOrWhiteSpace(ntpServer) || _memoriserDernierNtp is null)
        {
            return;
        }

        var nom = ntpServer.Trim();
        var nomIdentique = string.Equals(etat.DernierServeurHeureNtp, nom, StringComparison.Ordinal);
        var versionIdentique = string.IsNullOrWhiteSpace(versionCourante)
            || string.Equals(etat.DerniereVersionAlmaproNtp, versionCourante, StringComparison.OrdinalIgnoreCase);
        if (nomIdentique && versionIdentique)
        {
            return;
        }

        _memoriserDernierNtp(nom, versionCourante);
    }

    private static string? PremierNonVide(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) ? a : (!string.IsNullOrWhiteSpace(b) ? b : null);
}
