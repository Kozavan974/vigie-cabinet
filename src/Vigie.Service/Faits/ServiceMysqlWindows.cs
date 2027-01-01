using System.Runtime.InteropServices;
using Vigie.Core.Faits;
using Windows.Win32;
using Windows.Win32.System.Services;

namespace Vigie.Service.Faits;

/// <summary>
/// Service MySQL en lecture seule : EnumServicesStatusEx, QueryServiceConfig, QueryServiceStatus.
/// </summary>
public sealed class ServiceMysqlWindows : ISondeServiceMysql
{
    private const int ErrorMoreData = 234;
    private static readonly TimeSpan DureeCache = TimeSpan.FromSeconds(20);
    private readonly object _verrou = new();
    private LectureServiceMysql? _cache;
    private string? _cachePrefere;
    private DateTimeOffset _cacheLe;

    public LectureServiceMysql Lire(string? cheminMyIniPrefere)
    {
        var maintenant = DateTimeOffset.UtcNow;
        lock (_verrou)
        {
            if (_cache is not null
                && string.Equals(_cachePrefere, cheminMyIniPrefere, StringComparison.OrdinalIgnoreCase)
                && maintenant - _cacheLe < DureeCache)
            {
                return _cache;
            }
        }

        var lecture = LireSansCache(cheminMyIniPrefere);
        lock (_verrou)
        {
            _cache = lecture;
            _cachePrefere = cheminMyIniPrefere;
            _cacheLe = maintenant;
        }

        return lecture;
    }

    private static LectureServiceMysql LireSansCache(string? cheminMyIniPrefere)
    {
        try
        {
            using var scm = PInvoke.OpenSCManager(
                null,
                null,
                PInvoke.SC_MANAGER_CONNECT | PInvoke.SC_MANAGER_ENUMERATE_SERVICE);
            if (scm.IsInvalid)
            {
                return new LectureServiceMysql { EnumerationEchouee = true };
            }

            var noms = EnumererNoms(scm);
            if (noms is null)
            {
                return new LectureServiceMysql { EnumerationEchouee = true };
            }

            Candidat? choisi = null;
            Candidat? nommeMysql = null;
            Candidat? premierMysqld = null;
            foreach (var nom in noms)
            {
                var candidat = LireCandidat(scm, nom);
                if (candidat is null)
                {
                    continue;
                }

                if (!AnalyseAlmaPro.EstProgrammeMysql(candidat.LigneCommande))
                {
                    continue;
                }

                premierMysqld ??= candidat;
                if (string.Equals(nom, "MySQL", StringComparison.OrdinalIgnoreCase))
                {
                    nommeMysql = candidat;
                }

                var defaults = AnalyseAlmaPro.ExtraireDefaultsFile(candidat.LigneCommande);
                if (!string.IsNullOrWhiteSpace(cheminMyIniPrefere)
                    && CheminsEgaux(defaults, cheminMyIniPrefere))
                {
                    choisi = candidat;
                    break;
                }
            }

            choisi ??= nommeMysql ?? premierMysqld;
            if (choisi is null)
            {
                return new LectureServiceMysql { Trouve = false };
            }

            return new LectureServiceMysql
            {
                Trouve = true,
                Nom = choisi.Nom,
                Etat = choisi.Etat,
                TypeDemarrage = choisi.TypeDemarrage,
                CheminMyIni = ResoudreMyIni(choisi.LigneCommande),
            };
        }
        catch (Exception)
        {
            return new LectureServiceMysql { EnumerationEchouee = true };
        }
    }

    private static List<string>? EnumererNoms(CloseServiceHandleSafeHandle scm)
    {
        var noms = new List<string>();
        uint reprise = 0;
        uint besoin = 0;
        uint rendus = 0;
        bool premierOk;
        unsafe
        {
            premierOk = PInvoke.EnumServicesStatusEx(
                scm,
                SC_ENUM_TYPE.SC_ENUM_PROCESS_INFO,
                ENUM_SERVICE_TYPE.SERVICE_WIN32,
                ENUM_SERVICE_STATE.SERVICE_STATE_ALL,
                null,
                0,
                out besoin,
                out rendus,
                ref reprise,
                null);
        }

        if (!premierOk)
        {
            var errPremier = Marshal.GetLastPInvokeError();
            if (errPremier != ErrorMoreData)
            {
                return null;
            }
        }

        if (besoin == 0)
        {
            return noms;
        }

        while (true)
        {
            var tampon = new byte[besoin];
            bool encore;
            unsafe
            {
                fixed (byte* p = tampon)
                {
                    var ok = PInvoke.EnumServicesStatusEx(
                        scm,
                        SC_ENUM_TYPE.SC_ENUM_PROCESS_INFO,
                        ENUM_SERVICE_TYPE.SERVICE_WIN32,
                        ENUM_SERVICE_STATE.SERVICE_STATE_ALL,
                        p,
                        (uint)tampon.Length,
                        out besoin,
                        out rendus,
                        ref reprise,
                        null);
                    var err = Marshal.GetLastPInvokeError();
                    if (!ok && err != ErrorMoreData)
                    {
                        return null;
                    }

                    encore = !ok && err == ErrorMoreData;
                    var entrees = (ENUM_SERVICE_STATUS_PROCESSW*)p;
                    for (var i = 0; i < rendus; i++)
                    {
                        var nom = entrees[i].lpServiceName.ToString();
                        if (!string.IsNullOrWhiteSpace(nom))
                        {
                            noms.Add(nom);
                        }
                    }
                }
            }

            if (!encore)
            {
                return noms;
            }
        }
    }

    private static Candidat? LireCandidat(CloseServiceHandleSafeHandle scm, string nom)
    {
        using var service = PInvoke.OpenService(
            scm,
            nom,
            PInvoke.SERVICE_QUERY_STATUS | PInvoke.SERVICE_QUERY_CONFIG);
        if (service.IsInvalid)
        {
            return null;
        }

        SERVICE_STATUS statut = default;
        if (!PInvoke.QueryServiceStatus(service, out statut))
        {
            return null;
        }

        uint besoin = 0;
        unsafe
        {
            PInvoke.QueryServiceConfig(service, null, 0, out besoin);
        }

        if (besoin == 0)
        {
            return null;
        }

        var tampon = new byte[besoin];
        unsafe
        {
            fixed (byte* p = tampon)
            {
                if (!PInvoke.QueryServiceConfig(service, (QUERY_SERVICE_CONFIGW*)p, besoin, out _))
                {
                    return null;
                }

                var cfg = *(QUERY_SERVICE_CONFIGW*)p;
                return new Candidat(
                    nom,
                    cfg.lpBinaryPathName.ToString() ?? "",
                    (int)statut.dwCurrentState,
                    (int)cfg.dwStartType);
            }
        }
    }

    private static string? ResoudreMyIni(string ligne)
    {
        var defaults = AnalyseAlmaPro.ExtraireDefaultsFile(ligne);
        if (!string.IsNullOrWhiteSpace(defaults) && File.Exists(defaults))
        {
            return defaults;
        }

        var exe = AnalyseAlmaPro.ExtraireExecutable(ligne);
        if (string.IsNullOrWhiteSpace(exe))
        {
            return defaults;
        }

        try
        {
            var dossier = Path.GetDirectoryName(exe);
            if (!string.IsNullOrWhiteSpace(dossier))
            {
                var local = Path.Combine(dossier, "my.ini");
                if (File.Exists(local))
                {
                    return local;
                }

                var parent = Directory.GetParent(dossier)?.FullName;
                if (!string.IsNullOrWhiteSpace(parent))
                {
                    var voisin = Path.Combine(parent, "my.ini");
                    if (File.Exists(voisin))
                    {
                        return voisin;
                    }
                }
            }
        }
        catch (Exception)
        {
        }

        return defaults;
    }

    private static bool CheminsEgaux(string? a, string? b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
        {
            return false;
        }

        try
        {
            return string.Equals(
                Path.GetFullPath(a.Trim().Trim('"')),
                Path.GetFullPath(b.Trim().Trim('"')),
                StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }

    private sealed record Candidat(string Nom, string LigneCommande, int Etat, int TypeDemarrage);
}
