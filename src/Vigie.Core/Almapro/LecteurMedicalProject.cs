using System.Net;

namespace Vigie.Core.Almapro;

/// <summary>
/// Lecteur de MedicalProject.ini (règle 14). S’appuie sur le lecteur commun.
/// </summary>
public sealed class LecteurMedicalProject
{
    public const int TailleMaxOctets = LectureOctets.TailleIni;

    public static readonly TimeSpan DelaiResolution = TimeSpan.FromSeconds(2);

    private readonly IResolveurNom _resolveur;
    private readonly Func<IReadOnlyList<IPAddress>> _adressesLocales;
    private readonly Func<string> _nomMachine;
    private readonly LecteurFichiersAlmaPro _lecteur;

    public LecteurMedicalProject(
        IResolveurNom? resolveur = null,
        Func<IReadOnlyList<IPAddress>>? adressesLocales = null,
        Func<string>? nomMachine = null,
        LecteurFichiersAlmaPro? lecteur = null)
    {
        _resolveur = resolveur ?? new ResolveurNomSysteme();
        _adressesLocales = adressesLocales ?? LireAdressesLocales;
        _nomMachine = nomMachine ?? (() => Environment.MachineName);
        _lecteur = lecteur ?? new LecteurFichiersAlmaPro();
    }

    public LectureMedicalProject LireDepuisDossierWindows(string? dossierWindows = null)
    {
        var dossier = dossierWindows ?? Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var principal = Path.Combine(dossier, "MedicalProject.ini");
        var lecture = LireFichier(principal, nomDeRepli: false);
        if (lecture.FichierPresent || lecture.FichierIllisible)
        {
            return lecture;
        }

        var repli = Path.Combine(dossier, "medicalprojet.ini");
        var lectureRepli = LireFichier(repli, nomDeRepli: true);
        if (lectureRepli.FichierPresent || lectureRepli.FichierIllisible)
        {
            return lectureRepli;
        }

        return LectureMedicalProject.Absent();
    }

    public LectureMedicalProject LireFichier(string chemin, bool nomDeRepli = false)
    {
        if (string.IsNullOrWhiteSpace(chemin))
        {
            return LectureMedicalProject.Illisible();
        }

        var ini = _lecteur.LireIniMedicalProject(chemin);
        if (ini.Statut == StatutLecture.Absent)
        {
            return LectureMedicalProject.Absent();
        }

        if (ini.Statut != StatutLecture.Lu || ini.Valeur is null)
        {
            var illisible = LectureMedicalProject.Illisible(ini.Motif ?? MotifLecture.ErreurLecture);
            if (ini.Statut == StatutLecture.Refuse)
            {
                return new LectureMedicalProject
                {
                    FichierPresent = true,
                    FichierIllisible = true,
                    Motif = ini.Motif,
                    BaseIci = false,
                };
            }

            return illisible;
        }

        return Completer(ini.Valeur, ini.CleEnDouble, nomDeRepli);
    }

    public LectureMedicalProject Analyser(ReadOnlySpan<byte> octets, bool nomDeRepli = false)
    {
        if (octets.Length > TailleMaxOctets)
        {
            return LectureMedicalProject.Illisible(MotifLecture.TropGros);
        }

        var texte = DecodeurTexte.Decoder(octets);
        var ini = LecteurIni.Analyser(
            texte,
            (s, c) =>
                (LecteurIni.CleEgale(s, "ALMAPRO") && LecteurIni.CleEgale(c, "VERSION"))
                || (LecteurIni.CleEgale(s, "CHEMIN")
                    && (LecteurIni.CleEgale(c, "SERVERNAME")
                        || LecteurIni.CleEgale(c, "CHEMIN_RESEAU")
                        || LecteurIni.CleEgale(c, "NOM_PARTAGE_DISQUE_SERVEUR")
                        || LecteurIni.CleEgale(c, "REP_ALMAPRO_PARTAGE")
                        || LecteurIni.CleEgale(c, "REP_BDMED_PARTAGE")))
                || (LecteurIni.CleEgale(s, "Sauvegarde") && LecteurIni.CleEgale(c, "Path"))
                || (LecteurIni.CleEgale(s, "ACCES_DISTANT") && LecteurIni.CleEgale(c, "RECONNEXION_AUTOMATIQUE"))
                || (LecteurIni.CleEgale(s, "DMP") && LecteurIni.CleEgale(c, "NIVEAUERREUR")));
        return Completer(ini, ini.CleEnDouble, nomDeRepli);
    }

    private LectureMedicalProject Completer(ResultatIni ini, bool cleEnDouble, bool nomDeRepli)
    {
        var version = LecteurIni.Valeur(ini, "ALMAPRO", "VERSION");
        var serverName = LecteurIni.Valeur(ini, "CHEMIN", "SERVERNAME");
        var partage = LecteurIni.Booleen(LecteurIni.Valeur(ini, "CHEMIN", "REP_ALMAPRO_PARTAGE"));
        var partageBdmed = LecteurIni.Booleen(LecteurIni.Valeur(ini, "CHEMIN", "REP_BDMED_PARTAGE"));
        var sauvegarde = LecteurIni.Valeur(ini, "Sauvegarde", "Path");
        var reconnexion = LecteurIni.Booleen(LecteurIni.Valeur(ini, "ACCES_DISTANT", "RECONNEXION_AUTOMATIQUE"));
        var niveau = LecteurIni.Valeur(ini, "DMP", "NIVEAUERREUR");
        var cheminReseau = LecteurIni.Valeur(ini, "CHEMIN", "CHEMIN_RESEAU");
        var nomPartage = LecteurIni.Valeur(ini, "CHEMIN", "NOM_PARTAGE_DISQUE_SERVEUR");

        var nom = serverName?.Trim() ?? "";
        var baseIci = false;
        var tailscale = false;
        var publique = false;
        var privee = false;
        var nomAResoudre = false;

        if (nom.Length == 0
            || nom.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || nom.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
            || nom == ".")
        {
            baseIci = true;
        }
        else if (IPAddress.TryParse(nom, out var ip))
        {
            tailscale = AdressesReseau.EstTailscale(ip);
            privee = AdressesReseau.EstPriveeOuLocale(ip);
            publique = AdressesReseau.EstPublique(ip);
            baseIci = AdresseDesigneCePoste(ip);
        }
        else
        {
            nomAResoudre = true;
            if (nom.Equals(_nomMachine(), StringComparison.OrdinalIgnoreCase))
            {
                baseIci = true;
            }
            else
            {
                var resolues = _resolveur.Resoudre(nom, DelaiResolution);
                foreach (var adresse in resolues)
                {
                    if (AdresseDesigneCePoste(adresse))
                    {
                        baseIci = true;
                        break;
                    }

                    if (AdressesReseau.EstTailscale(adresse))
                    {
                        tailscale = true;
                    }
                    else if (AdressesReseau.EstPublique(adresse))
                    {
                        publique = true;
                    }
                    else if (AdressesReseau.EstPriveeOuLocale(adresse))
                    {
                        privee = true;
                    }
                }
            }
        }

        return new LectureMedicalProject
        {
            FichierPresent = true,
            NomDeRepli = nomDeRepli,
            Version = version,
            ServerName = string.IsNullOrWhiteSpace(serverName) ? null : serverName.Trim(),
            CleServerNameEnDouble = ini.Doubles.Contains("CHEMIN/SERVERNAME"),
            CleEnDouble = cleEnDouble,
            CheminReseau = string.IsNullOrWhiteSpace(cheminReseau) ? null : cheminReseau,
            NomPartageDisqueServeur = string.IsNullOrWhiteSpace(nomPartage) ? null : nomPartage,
            RepAlmaproPartage = partage,
            RepBdmedPartage = partageBdmed,
            CheminSauvegarde = string.IsNullOrWhiteSpace(sauvegarde) ? null : sauvegarde,
            ReconnexionAutomatique = reconnexion,
            NiveauErreur = string.IsNullOrWhiteSpace(niveau) ? null : niveau,
            BaseIci = baseIci,
            AdresseTailscale = tailscale,
            AdressePublique = publique,
            AdressePrivee = privee,
            NomAResoudre = nomAResoudre,
        };
    }

    private bool AdresseDesigneCePoste(IPAddress adresse)
    {
        if (IPAddress.IsLoopback(adresse))
        {
            return true;
        }

        foreach (var locale in _adressesLocales())
        {
            if (locale.Equals(adresse))
            {
                return true;
            }
        }

        return false;
    }

    private static IReadOnlyList<IPAddress> LireAdressesLocales()
    {
        try
        {
            return Dns.GetHostAddresses(Dns.GetHostName());
        }
        catch (Exception)
        {
            return [];
        }
    }
}
