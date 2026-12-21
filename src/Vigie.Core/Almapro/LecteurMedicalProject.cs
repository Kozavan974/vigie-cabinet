using System.Net;
using System.Text;

namespace Vigie.Core.Almapro;

/// <summary>
/// Lecteur unique de MedicalProject.ini (règle 14). Liste blanche stricte.
/// </summary>
public sealed class LecteurMedicalProject
{
    public const int TailleMaxOctets = 64 * 1024;

    public static readonly TimeSpan DelaiResolution = TimeSpan.FromSeconds(2);

    private static readonly HashSet<string> ClesAutorisees = new(StringComparer.OrdinalIgnoreCase)
    {
        "ALMAPRO/VERSION",
        "CHEMIN/SERVERNAME",
        "CHEMIN/REP_ALMAPRO_PARTAGE",
        "Sauvegarde/Path",
    };

    private readonly IResolveurNom _resolveur;
    private readonly Func<IReadOnlyList<IPAddress>> _adressesLocales;
    private readonly Func<string> _nomMachine;

    public LecteurMedicalProject(
        IResolveurNom? resolveur = null,
        Func<IReadOnlyList<IPAddress>>? adressesLocales = null,
        Func<string>? nomMachine = null)
    {
        _resolveur = resolveur ?? new ResolveurNomSysteme();
        _adressesLocales = adressesLocales ?? LireAdressesLocales;
        _nomMachine = nomMachine ?? (() => Environment.MachineName);
    }

    public LectureMedicalProject LireDepuisDossierWindows(string? dossierWindows = null)
    {
        var dossier = dossierWindows ?? Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var principal = Path.Combine(dossier, "MedicalProject.ini");
        if (FichierPresent(principal))
        {
            return LireFichier(principal, nomDeRepli: false);
        }

        var repli = Path.Combine(dossier, "medicalprojet.ini");
        if (FichierPresent(repli))
        {
            return LireFichier(repli, nomDeRepli: true);
        }

        return LectureMedicalProject.Absent();
    }

    public LectureMedicalProject LireFichier(string chemin, bool nomDeRepli = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(chemin);
        if (!FichierPresent(chemin))
        {
            return LectureMedicalProject.Absent();
        }

        byte[] octets;
        try
        {
            using var flux = new FileStream(
                chemin,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            if (flux.Length > TailleMaxOctets)
            {
                return LectureMedicalProject.Illisible();
            }

            octets = new byte[flux.Length];
            var lus = 0;
            while (lus < octets.Length)
            {
                var n = flux.Read(octets, lus, octets.Length - lus);
                if (n == 0)
                {
                    break;
                }

                lus += n;
            }

            if (lus != octets.Length)
            {
                Array.Resize(ref octets, lus);
            }
        }
        catch (Exception)
        {
            return LectureMedicalProject.Illisible();
        }

        return Analyser(octets, nomDeRepli);
    }

    public LectureMedicalProject Analyser(ReadOnlySpan<byte> octets, bool nomDeRepli = false)
    {
        if (octets.Length > TailleMaxOctets)
        {
            return LectureMedicalProject.Illisible();
        }

        var texte = Decoder(octets);
        string? version = null;
        string? serverName = null;
        var serverNameVu = false;
        var serverNameDouble = false;
        bool? partage = null;
        var partageVu = false;
        string? sauvegarde = null;
        var sauvegardeVue = false;
        var section = "";

        using var lecteur = new StringReader(texte);
        while (lecteur.ReadLine() is { } ligneBrute)
        {
            var ligne = ligneBrute.Trim();
            if (ligne.Length == 0 || ligne[0] == ';')
            {
                continue;
            }

            if (ligne[0] == '[' && ligne[^1] == ']')
            {
                section = ligne[1..^1].Trim();
                continue;
            }

            var egal = ligne.IndexOf('=');
            if (egal <= 0)
            {
                continue;
            }

            var cle = ligne[..egal].Trim();
            var valeur = ligne[(egal + 1)..].Trim();
            var identite = section + "/" + cle;
            if (!EstAutorisee(identite))
            {
                continue;
            }

            if (CleEgale(section, "ALMAPRO") && CleEgale(cle, "VERSION") && version is null)
            {
                version = valeur;
            }
            else if (CleEgale(section, "CHEMIN") && CleEgale(cle, "SERVERNAME"))
            {
                if (serverNameVu)
                {
                    serverNameDouble = true;
                }
                else
                {
                    serverName = valeur;
                    serverNameVu = true;
                }
            }
            else if (CleEgale(section, "CHEMIN") && CleEgale(cle, "REP_ALMAPRO_PARTAGE") && !partageVu)
            {
                partage = LireBooleen(valeur);
                partageVu = true;
            }
            else if (CleEgale(section, "Sauvegarde") && CleEgale(cle, "Path") && !sauvegardeVue)
            {
                sauvegarde = valeur;
                sauvegardeVue = true;
            }
        }

        return Completer(version, serverName, serverNameDouble, partage, sauvegarde, nomDeRepli);
    }

    private LectureMedicalProject Completer(
        string? version,
        string? serverName,
        bool serverNameDouble,
        bool? partage,
        string? sauvegarde,
        bool nomDeRepli)
    {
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
            CleServerNameEnDouble = serverNameDouble,
            RepAlmaproPartage = partage,
            CheminSauvegarde = string.IsNullOrWhiteSpace(sauvegarde) ? null : sauvegarde,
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

    private static bool EstAutorisee(string identite)
    {
        foreach (var autorisee in ClesAutorisees)
        {
            if (string.Equals(autorisee, identite, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool CleEgale(string a, string b) =>
        string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static bool? LireBooleen(string valeur)
    {
        if (valeur.Equals("TRUE", StringComparison.OrdinalIgnoreCase) || valeur == "1")
        {
            return true;
        }

        if (valeur.Equals("FALSE", StringComparison.OrdinalIgnoreCase) || valeur == "0")
        {
            return false;
        }

        return null;
    }

    private static string Decoder(ReadOnlySpan<byte> octets)
    {
        if (octets.Length >= 3 && octets[0] == 0xEF && octets[1] == 0xBB && octets[2] == 0xBF)
        {
            return Encoding.UTF8.GetString(octets[3..]);
        }

        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        try
        {
            return utf8.GetString(octets);
        }
        catch (DecoderFallbackException)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(1252).GetString(octets);
        }
    }

    private static bool FichierPresent(string chemin)
    {
        try
        {
            return File.Exists(chemin);
        }
        catch (Exception)
        {
            return false;
        }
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
