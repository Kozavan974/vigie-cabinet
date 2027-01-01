using System.Net;
using Vigie.Core.Almapro;
using Vigie.Core.Stockage;

namespace Vigie.Core.Faits;

/// <summary>
/// Assemble les faits du groupe Réseau. La fenêtre de 90 s de NET-06 vit ici.
/// </summary>
public sealed class CollecteurFaitsReseau : ISourceFaitsReseau
{
    private readonly ISondeCarteReseau _cartes;
    private readonly ISondeProfilConnexion _profils;
    private readonly ISondeGroupesPareFeu _groupes;
    private readonly ISondeServicesDecouverte _services;
    private readonly ISondeTcp _tcp;
    private readonly ISondePresenceVigie _presence;
    private readonly ISondeVirtualisationAlmaPro _virtualisation;
    private readonly ISondeSessionControle _session;
    private readonly IResolveurNom _resolveur;
    private readonly LecteurMedicalProject _medical;
    private readonly Func<EtatPoste> _lireEtat;
    private readonly Func<bool> _sessionOuverte;
    private readonly Func<int> _portMysqlLocal;
    private readonly Func<string> _nomMachine;
    private readonly Func<string?> _dossierWindows;
    private readonly TimeProvider _horloge;
    private readonly object _verrou = new();
    private readonly TimeSpan _dureeCache = TimeSpan.FromSeconds(20);
    private DateTimeOffset? _premierEchecTotal;
    private bool? _virtualisationObservee;
    private FaitsReseau? _cache;
    private DateTimeOffset _cacheLe;

    public CollecteurFaitsReseau(
        ISondeCarteReseau cartes,
        ISondeProfilConnexion profils,
        ISondeGroupesPareFeu groupes,
        ISondeServicesDecouverte services,
        ISondeTcp tcp,
        ISondePresenceVigie presence,
        ISondeVirtualisationAlmaPro virtualisation,
        ISondeSessionControle session,
        Func<EtatPoste> lireEtat,
        Func<bool> sessionOuverte,
        Func<int>? portMysqlLocal = null,
        IResolveurNom? resolveur = null,
        LecteurMedicalProject? medical = null,
        LecteurFichiersAlmaPro? lecteur = null,
        Func<string>? nomMachine = null,
        Func<string?>? dossierWindows = null,
        TimeProvider? horloge = null)
    {
        _cartes = cartes;
        _profils = profils;
        _groupes = groupes;
        _services = services;
        _tcp = tcp;
        _presence = presence;
        _virtualisation = virtualisation;
        _session = session;
        _lireEtat = lireEtat;
        _sessionOuverte = sessionOuverte;
        _portMysqlLocal = portMysqlLocal ?? (() => AnalyseAlmaPro.PortMysqlDefaut);
        _resolveur = resolveur ?? new ResolveurNomSysteme();
        var lecteurAlma = lecteur ?? new LecteurFichiersAlmaPro();
        _medical = medical ?? new LecteurMedicalProject(resolveur: _resolveur, lecteur: lecteurAlma);
        _nomMachine = nomMachine ?? (() => Environment.MachineName);
        _dossierWindows = dossierWindows ?? (() => null);
        _horloge = horloge ?? TimeProvider.System;
    }

    public FaitsReseau Lire() => Lire(Cout.Leger);

    public FaitsReseau Lire(Cout cout)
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

        var faits = Assembler();
        lock (_verrou)
        {
            _cache = faits;
            _cacheLe = maintenant;
        }

        return faits;
    }

    private FaitsReseau Assembler()
    {
        var etat = _lireEtat();
        var role = string.IsNullOrWhiteSpace(etat.Role) ? "posteCabinet" : etat.Role;
        var hors = etat.HorsDuCabinet;
        var maintenant = _horloge.GetUtcNow();
        var medical = _medical.LireDepuisDossierWindows(_dossierWindows());
        var nomMachine = _nomMachine();
        var adresseServeur = etat.Appairage.AdresseServeur;
        var client = role is "posteCabinet" or "posteADistance";
        var distant = role == "posteADistance";
        var sessionOuverte = _sessionOuverte();
        Task<LectureSessionNet08>? t08 = null;
        Task<LectureSessionNet09>? t09 = null;
        if (client && sessionOuverte)
        {
            t08 = Task.Run(_session.LireNet08);
            t09 = Task.Run(_session.LireNet09);
        }

        LectureCarteReseau carte;
        if (distant)
        {
            carte = _cartes.LireCarteTailscale();
        }
        else if (client)
        {
            carte = LireCarteVersServeur(adresseServeur);
        }
        else
        {
            carte = _cartes.LireRouteParDefaut();
        }

        var carteTailscaleAbsente = distant && (!carte.Trouvee || !carte.Connectee);
        var carteAbsente = !distant && (!carte.Trouvee || !carte.Connectee);
        int? categorie = null;
        var masque = 0;
        if (!carteTailscaleAbsente && !carteAbsente && carte.IfIndex != 0)
        {
            var profil = _profils.Lire(carte.IfIndex);
            if (profil.Trouve && profil.NetworkCategory is int cat && AnalyseReseau.CategorieConnue(cat))
            {
                categorie = cat;
                masque = AnalyseReseau.MasquePareFeuDepuisCategorie(cat);
            }
        }

        var groupes = masque == 0
            ? new LectureGroupesPareFeu { Echouee = true }
            : _groupes.Lire(masque);
        var services = _services.Lire();

        var portRecu = etat.PortMysqlServeur is int p && p > 0;
        var port = client
            ? (portRecu ? etat.PortMysqlServeur!.Value : AnalyseAlmaPro.PortMysqlDefaut)
            : _portMysqlLocal();

        var joignable = _presence.ServeurJoignable;
        var nomIntrouvable = false;
        var tcpMysql = false;
        var tcpSmb = false;
        Task<LectureSondeTcp>? tMysql = null;
        Task<LectureSondeTcp>? tSmb = null;
        if (client && !hors && !string.IsNullOrWhiteSpace(adresseServeur))
        {
            tMysql = Task.Run(() => _tcp.Sonder(adresseServeur, port));
            tSmb = Task.Run(() => _tcp.Sonder(adresseServeur, AnalyseReseau.PortSmb));
        }

        var serverName = medical.FichierIllisible ? null : medical.ServerName;
        var absentOuLocal = client && (medical.FichierIllisible
            ? false
            : AnalyseReseau.EstNomLocal(serverName, nomMachine) || string.IsNullOrWhiteSpace(serverName));
        if (client && !medical.FichierPresent)
        {
            absentOuLocal = true;
        }

        var adresseInconnue = client && string.IsNullOrWhiteSpace(adresseServeur);
        var adresseDifferente = false;
        if (client && !absentOuLocal && !adresseInconnue && !string.IsNullOrWhiteSpace(serverName))
        {
            var a = AnalyseReseau.ResoudreOuIp(serverName, _resolveur);
            var b = AnalyseReseau.ResoudreOuIp(adresseServeur, _resolveur);
            if (a.Count == 0 || b.Count == 0)
            {
                adresseDifferente = false;
            }
            else
            {
                adresseDifferente = !AnalyseReseau.AdressesSeRecoupent(a, b);
            }
        }

        var virt = _virtualisation.Lire();
        lock (_verrou)
        {
            if (virt.ProcessusTrouve)
            {
                _virtualisationObservee = virt.Autorisee && virt.Active;
            }
        }

        bool? virtObservee;
        lock (_verrou)
        {
            virtObservee = _virtualisationObservee;
        }

        if (tMysql is not null && tSmb is not null)
        {
            Task.WaitAll(tMysql, tSmb);
            var mysql = tMysql.Result;
            var smb = tSmb.Result;
            nomIntrouvable = mysql.NomIntrouvable || smb.NomIntrouvable;
            tcpMysql = mysql.Reussi;
            tcpSmb = smb.Reussi;
        }

        LectureSessionNet08 net08 = new();
        LectureSessionNet09 net09 = new();
        if (t08 is not null && t09 is not null)
        {
            Task.WaitAll(t08, t09);
            net08 = t08.Result;
            net09 = t09.Result;
        }

        var echecTotal = client && !hors && !joignable && !tcpMysql && !tcpSmb;
        bool fenetre;
        lock (_verrou)
        {
            if (hors || !echecTotal)
            {
                _premierEchecTotal = null;
                fenetre = false;
            }
            else
            {
                _premierEchecTotal ??= maintenant;
                fenetre = maintenant - _premierEchecTotal.Value >= AnalyseReseau.FenetreNet06;
            }
        }

        var copieLue = net09.Repondu && net09.CopiePresente;
        var copieDifferente = false;
        if (copieLue)
        {
            copieDifferente = !string.Equals(net09.ServerName ?? "", serverName ?? "", StringComparison.OrdinalIgnoreCase)
                || !string.Equals(net09.CheminReseau ?? "", medical.CheminReseau ?? "", StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrWhiteSpace(net09.Version)
                    && !string.IsNullOrWhiteSpace(medical.Version)
                    && !string.Equals(net09.Version, medical.Version, StringComparison.OrdinalIgnoreCase));
        }

        var virtActive = virt.ProcessusTrouve
            ? virt.Autorisee && virt.Active
            : virtObservee == true;

        return new FaitsReseau
        {
            Role = role,
            HorsDuCabinet = hors,
            SessionOuverte = sessionOuverte,
            CarteAbsente = carteAbsente,
            CarteTailscaleAbsente = carteTailscaleAbsente,
            CategorieReseau = categorie,
            MasquePareFeu = masque,
            LecturePareFeuEchouee = groupes.Echouee || (categorie is null && !carteAbsente && !carteTailscaleAbsente),
            GroupeDecouverteActif = groupes.DecouverteActive,
            GroupePartageActif = groupes.PartageActif,
            IdentifiantGroupeDecouverte = groupes.IdentifiantDecouverte,
            IdentifiantGroupePartage = groupes.IdentifiantPartage,
            AccesScmEchoue = services.AccesScmEchoue,
            FdResPubPresent = services.FdResPubPresent,
            FdResPubDemarre = services.FdResPubDemarre,
            SsdpSrvPresent = services.SsdpSrvPresent,
            SsdpSrvDemarre = services.SsdpSrvDemarre,
            ServeurJoignable = joignable,
            NomServeurIntrouvable = nomIntrouvable,
            TcpMysqlOk = tcpMysql,
            TcpSmbOk = tcpSmb,
            PortMysql = port,
            PortMysqlRecu = !client || portRecu,
            EchecTotalNet06 = echecTotal,
            FenetreNet06Atteinte = fenetre,
            AdresseServeur = adresseServeur,
            ServerName = serverName,
            ServerNameAbsentOuLocal = absentOuLocal,
            AdresseServeurInconnue = adresseInconnue,
            AdresseDifferente = adresseDifferente,
            CopieProfilLue = copieLue,
            CopieProfilDifferente = copieDifferente,
            VirtualisationActive = virtActive,
            VirtualisationObservee = virtObservee,
            CheminReseauVide = net08.CheminReseauVide || (client && sessionOuverte && net08.Repondu && string.IsNullOrWhiteSpace(medical.CheminReseau)),
            CheminMedAbsent = net08.CheminMedAbsent,
            AccesCheminReseauOk = net08.AccesCheminReseauOk,
            AccesCheminMedOk = net08.AccesCheminMedOk,
            CodeErreurCheminReseau = net08.CodeErreurCheminReseau,
            CodeErreurCheminMed = net08.CodeErreurCheminMed,
            SessionSansReponse = client && sessionOuverte && (!net08.Repondu || !net09.Repondu),
        };
    }

    private LectureCarteReseau LireCarteVersServeur(string? adresseServeur)
    {
        if (string.IsNullOrWhiteSpace(adresseServeur))
        {
            return _cartes.LireRouteParDefaut();
        }

        var resolues = AnalyseReseau.ResoudreOuIp(adresseServeur, _resolveur);
        if (resolues.Count == 0)
        {
            return new LectureCarteReseau();
        }

        return _cartes.LireRouteVers(resolues[0]);
    }
}
