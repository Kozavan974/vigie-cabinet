using System.Globalization;
using Vigie.Core;
using Vigie.Core.Almapro;

namespace Vigie.Core.Faits;

/// <summary>
/// Assemble les faits AlmaPro à partir des lecteurs et des sondes.
/// </summary>
public sealed class CollecteurFaitsAlmaPro : ISourceFaitsAlmaPro
{
    private readonly LecteurFichiersAlmaPro _lecteur;
    private readonly LecteurMedicalProject _medical;
    private readonly ISondeServiceMysql _mysql;
    private readonly ISondePareFeuAlmaPro _pareFeu;
    private readonly ISondePartagesAlmaPro _partages;
    private readonly ISondeDroitsNtfs _droits;
    private readonly ISondeDefenderAlmaPro _defender;
    private readonly ISondeBibliothequesAlmaPro _bibliotheques;
    private readonly ISondeCopieProfil _copieProfil;
    private readonly IResolveurDossierBdmed _bdmed;
    private readonly Func<string> _dossierAlmapro;
    private readonly Func<string?> _dossierWindows;
    private readonly TimeProvider _horloge;
    private readonly bool _horsPoste;
    private readonly object _verrou = new();
    private readonly TimeSpan _dureeCache = TimeSpan.FromSeconds(20);
    private FaitsAlmaPro? _cacheLeger;
    private FaitsAlmaPro? _cacheLourd;
    private DateTimeOffset _cacheLegerLe;
    private DateTimeOffset _cacheLourdLe;

    public CollecteurFaitsAlmaPro(
        ISondeServiceMysql mysql,
        ISondePareFeuAlmaPro pareFeu,
        ISondePartagesAlmaPro partages,
        ISondeDroitsNtfs droits,
        ISondeDefenderAlmaPro defender,
        ISondeBibliothequesAlmaPro bibliotheques,
        ISondeCopieProfil copieProfil,
        IResolveurDossierBdmed bdmed,
        Func<string> dossierAlmapro,
        Func<string?>? dossierWindows = null,
        TimeProvider? horloge = null,
        LecteurFichiersAlmaPro? lecteur = null,
        LecteurMedicalProject? medical = null,
        bool horsPoste = false)
    {
        _mysql = mysql;
        _pareFeu = pareFeu;
        _partages = partages;
        _droits = droits;
        _defender = defender;
        _bibliotheques = bibliotheques;
        _copieProfil = copieProfil;
        _bdmed = bdmed;
        _dossierAlmapro = dossierAlmapro;
        _dossierWindows = dossierWindows ?? (() => null);
        _horloge = horloge ?? TimeProvider.System;
        _lecteur = lecteur ?? new LecteurFichiersAlmaPro();
        _medical = medical ?? new LecteurMedicalProject(lecteur: _lecteur);
        _horsPoste = horsPoste;
    }

    public FaitsAlmaPro Lire() => Lire(Cout.Lourd);

    public FaitsAlmaPro Lire(Cout cout)
    {
        var maintenant = _horloge.GetUtcNow();
        lock (_verrou)
        {
            if (cout == Cout.Lourd
                && _cacheLourd is not null
                && maintenant - _cacheLourdLe < _dureeCache)
            {
                return _cacheLourd;
            }

            if (cout == Cout.Leger
                && _cacheLeger is not null
                && maintenant - _cacheLegerLe < _dureeCache)
            {
                return _cacheLeger;
            }
        }

        var faits = Assembler(cout, maintenant);
        lock (_verrou)
        {
            if (cout == Cout.Lourd)
            {
                _cacheLourd = faits;
                _cacheLourdLe = maintenant;
            }
            else
            {
                _cacheLeger = faits;
                _cacheLegerLe = maintenant;
            }
        }

        return faits;
    }

    private FaitsAlmaPro Assembler(Cout cout, DateTimeOffset maintenant)
    {
        var dossier = _dossierAlmapro();
        var accessible = DossierAccessible(dossier);
        var uninstall = _lecteur.LireUninstall(Path.Combine(dossier, "uninstall.ini"), dossier);
        var fichiersRef = uninstall.EstLu && uninstall.Valeur is not null
            ? uninstall.Valeur.FichiersReference
            : [];
        var myIniN0 = PremierMyIniExistant(uninstall);

        var mysql = _mysql.Lire(myIniN0);
        var myIni = myIniN0 ?? mysql.CheminMyIni;
        var port = LirePort(myIni);

        var pareFeu = _pareFeu.Lire();
        var partages = _partages.Lire();
        var droitsAlma = accessible ? _droits.Lire(dossier) : null;

        var windows = _dossierWindows() ?? Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var param = _lecteur.LireParamPrescription(Path.Combine(windows, "paramprescription.ini"));
        var cheminMed = param.EstLu ? param.Valeur?.CheminMed : null;
        var resolution = _bdmed.Resoudre(cheminMed);
        var droitsBdmed = resolution.Present ? _droits.Lire(resolution.Dossier) : null;

        LectureDefenderAlmaPro defender;
        LectureBibliothequesAlmaPro libs;
        if (cout == Cout.Lourd)
        {
            defender = _defender.Lire(dossier);
            libs = _bibliotheques.Lire(dossier, fichiersRef);
        }
        else
        {
            defender = new LectureDefenderAlmaPro();
            libs = new LectureBibliothequesAlmaPro
            {
                DossierAccessible = accessible,
                AlmaProV4Present = ProgrammePresent(dossier),
            };
        }

        var almaver = _lecteur.LireAlmaver(Path.Combine(dossier, "almaver.ini"));
        var medical = _medical.LireDepuisDossierWindows(windows);
        var almaParams = _lecteur.LireAlmaParams(Path.Combine(dossier, "alma_params.ini"));
        var fonctions = new List<string>();
        if (almaParams.EstLu && almaParams.Valeur is not null)
        {
            foreach (var f in almaParams.Valeur.FonctionsActives)
            {
                fonctions.Add(f.Cle);
            }
        }

        return new FaitsAlmaPro
        {
            Maintenant = maintenant,
            DossierAlmapro = dossier,
            DossierAlmaproAccessible = accessible,
            EnumerationServicesEchouee = mysql.EnumerationEchouee,
            ServiceMysqlTrouve = mysql.Trouve,
            NomServiceMysql = mysql.Nom,
            EtatServiceMysql = mysql.Etat,
            TypeDemarrageMysql = mysql.TypeDemarrage,
            CheminMyIni = myIni,
            PortMysql = port,
            PareFeuTiersActif = pareFeu.PareFeuTiersActif,
            PareFeuWindowsActif = pareFeu.PareFeuWindowsActif,
            ProfilPareFeuActif = pareFeu.ProfilActif,
            AdresseLocale = pareFeu.AdresseLocale,
            PrefixeSousReseau = pareFeu.PrefixeSousReseau,
            LecturePareFeuEchouee = pareFeu.Echouee,
            ReglesPareFeu = pareFeu.Regles,
            EnumerationPartagesEchouee = partages.EnumerationEchouee,
            Partages = partages.Partages,
            DroitsNtfsAlmapro = droitsAlma,
            DossierBdmed = resolution.Dossier,
            DossierBdmedPresent = resolution.Present,
            CheminMedUncLocalAbsent = resolution.UncLocalAbsent,
            DroitsNtfsBdmed = droitsBdmed,
            AlmaProV4Present = libs.AlmaProV4Present,
            LectureDefenderEchouee = defender.Echouee,
            DetectionsDefender = defender.Detections,
            VersionAlmaver = almaver.EstLu ? almaver.Valeur?.Version : null,
            VersionMedicalProject = medical.Version,
            MedicalProjectNomDeRepli = medical.NomDeRepli,
            FonctionsEssai = fonctions,
            VersionCopieProfil = _copieProfil.VersionCopie(),
            FamilleWinDev = libs.Famille,
            AucunWdVm = libs.AucunWdVm,
            BibliothequesFamille = libs.FamilleCourante,
            FichiersFamilleManquants = libs.Manquants,
            VersionsFamilleIncoherentes = libs.VersionsIncoherentes,
            DmpConnectPresent = libs.DmpConnectPresent,
            MssConnectPresent = libs.MssConnectPresent,
            HorsPoste = _horsPoste,
        };
    }

    private int LirePort(string? myIni)
    {
        if (string.IsNullOrWhiteSpace(myIni) || !File.Exists(myIni))
        {
            return AnalyseAlmaPro.PortMysqlDefaut;
        }

        var lecture = _lecteur.LireMyIni(myIni);
        if (lecture.EstLu
            && int.TryParse(lecture.Valeur?.Port, NumberStyles.None, CultureInfo.InvariantCulture, out var port)
            && port is > 0 and < 65536)
        {
            return port;
        }

        return AnalyseAlmaPro.PortMysqlDefaut;
    }

    private string? PremierMyIniExistant(LectureFichier<LectureUninstall> uninstall)
    {
        if (!uninstall.EstLu || uninstall.Valeur is null)
        {
            return null;
        }

        foreach (var candidat in uninstall.Valeur.CheminsMyIni)
        {
            if (File.Exists(candidat) && _lecteur.LireMyIni(candidat).EstLu)
            {
                return candidat;
            }
        }

        return null;
    }

    private static bool DossierAccessible(string dossier)
    {
        try
        {
            return Directory.Exists(dossier);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool ProgrammePresent(string dossier)
    {
        try
        {
            return File.Exists(Path.Combine(dossier, "AlmaProV4.exe"));
        }
        catch (Exception)
        {
            return false;
        }
    }
}
