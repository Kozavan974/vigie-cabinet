using System.Diagnostics;
using Vigie.Core.Faits;

namespace Vigie.Service.Faits;

/// <summary>
/// Fichiers wd de la famille courante, versions de fichier, présence Icanopée.
/// Ne parcourt que le premier niveau du dossier AlmaPro.
/// </summary>
public sealed class BibliothequesAlmaproWindows : ISondeBibliothequesAlmaPro
{
    public LectureBibliothequesAlmaPro Lire(string dossierAlmapro, IReadOnlyList<string> fichiersReference)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dossierAlmapro) || !Directory.Exists(dossierAlmapro))
            {
                return new LectureBibliothequesAlmaPro { DossierAccessible = false, AucunWdVm = true };
            }

            var noms = new List<string>();
            foreach (var chemin in Directory.EnumerateFiles(dossierAlmapro))
            {
                var nom = Path.GetFileName(chemin);
                if (!string.IsNullOrWhiteSpace(nom))
                {
                    noms.Add(nom);
                }
            }

            var famille = 0;
            foreach (var nom in noms)
            {
                if (AnalyseAlmaPro.EstWdVm(nom, out var nnn) && nnn > famille)
                {
                    famille = nnn;
                }
            }

            var alma = noms.Exists(n => n.Equals("AlmaProV4.exe", StringComparison.OrdinalIgnoreCase));
            var dmp = noms.Exists(n => n.Equals("dmp-connect.dll", StringComparison.OrdinalIgnoreCase));
            var mss = noms.Exists(n => n.Equals("mssconnect.dll", StringComparison.OrdinalIgnoreCase));
            if (famille == 0)
            {
                return new LectureBibliothequesAlmaPro
                {
                    DossierAccessible = true,
                    AucunWdVm = true,
                    AlmaProV4Present = alma,
                    DmpConnectPresent = dmp,
                    MssConnectPresent = mss,
                };
            }

            var familleCourante = new List<BibliothequeFaits>();
            string? versionCommune = null;
            var incoherentes = false;
            foreach (var nom in noms)
            {
                if (!AnalyseAlmaPro.EstFamilleWinDev(nom, famille))
                {
                    continue;
                }

                var version = LireVersion(Path.Combine(dossierAlmapro, nom));
                familleCourante.Add(new BibliothequeFaits { Nom = nom, VersionFichier = version });
                if (string.IsNullOrWhiteSpace(version))
                {
                    incoherentes = true;
                    continue;
                }

                if (versionCommune is null)
                {
                    versionCommune = version;
                }
                else if (!string.Equals(versionCommune, version, StringComparison.OrdinalIgnoreCase))
                {
                    incoherentes = true;
                }
            }

            var manquants = new List<string>();
            foreach (var reference in fichiersReference)
            {
                var nom = AnalyseAlmaPro.NomFichierSur(reference);
                if (string.IsNullOrWhiteSpace(nom) || !AnalyseAlmaPro.EstFamilleWinDev(nom, famille))
                {
                    continue;
                }

                if (!noms.Exists(n => n.Equals(nom, StringComparison.OrdinalIgnoreCase)))
                {
                    manquants.Add(nom);
                }
            }

            return new LectureBibliothequesAlmaPro
            {
                DossierAccessible = true,
                Famille = famille,
                AucunWdVm = false,
                FamilleCourante = familleCourante,
                Manquants = manquants,
                VersionsIncoherentes = incoherentes,
                DmpConnectPresent = dmp,
                MssConnectPresent = mss,
                AlmaProV4Present = alma,
            };
        }
        catch (Exception)
        {
            return new LectureBibliothequesAlmaPro { DossierAccessible = false, AucunWdVm = true };
        }
    }

    private static string? LireVersion(string chemin)
    {
        try
        {
            return FileVersionInfo.GetVersionInfo(chemin).FileVersion?.Trim();
        }
        catch (Exception)
        {
            return null;
        }
    }
}
