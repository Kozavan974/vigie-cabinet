using System.Globalization;
using System.Runtime.InteropServices;
using Vigie.Core.Faits;

namespace Vigie.Service.Faits;

/// <summary>
/// Détections Defender : nom de menace et date seulement. Le chemin de ressource
/// sert à la comparaison, puis est oublié.
/// </summary>
public sealed class DefenderDetectionsWindows : ISondeDefenderAlmaPro
{
    public LectureDefenderAlmaPro Lire(string dossierAlmapro)
    {
        object? locatorObj = null;
        object? servicesObj = null;
        object? detectionsObj = null;
        object? menacesObj = null;
        try
        {
            var type = Type.GetTypeFromProgID("WbemScripting.SWbemLocator");
            if (type is null)
            {
                return new LectureDefenderAlmaPro { Echouee = true };
            }

            locatorObj = Activator.CreateInstance(type);
            if (locatorObj is null)
            {
                return new LectureDefenderAlmaPro { Echouee = true };
            }

            dynamic locator = locatorObj;
            servicesObj = locator.ConnectServer(".", @"root\Microsoft\Windows\Defender");
            if (servicesObj is null)
            {
                return new LectureDefenderAlmaPro { Echouee = true };
            }

            dynamic services = servicesObj;
            var noms = LireNomsMenaces(services, out menacesObj);
            detectionsObj = services.ExecQuery("SELECT * FROM MSFT_MpThreatDetection");
            var detections = new List<DetectionDefenderFaits>();
            foreach (dynamic detection in (dynamic)detectionsObj)
            {
                try
                {
                    if (!RessourceSousDossier(detection, dossierAlmapro))
                    {
                        continue;
                    }

                    string? nom = null;
                    try
                    {
                        var id = Convert.ToInt64(detection.ThreatID, CultureInfo.InvariantCulture);
                        noms.TryGetValue(id, out nom);
                    }
                    catch (Exception)
                    {
                    }

                    detections.Add(new DetectionDefenderFaits
                    {
                        NomMenace = nom,
                        DateDetection = LireDate(detection),
                        SousAlmapro = true,
                    });
                }
                catch (Exception)
                {
                }
                finally
                {
                    Liberer(detection);
                }
            }

            return new LectureDefenderAlmaPro { Detections = detections };
        }
        catch (Exception)
        {
            return new LectureDefenderAlmaPro { Echouee = true };
        }
        finally
        {
            Liberer(detectionsObj);
            Liberer(menacesObj);
            Liberer(servicesObj);
            Liberer(locatorObj);
        }
    }

    private static Dictionary<long, string> LireNomsMenaces(dynamic services, out object? menacesObj)
    {
        var noms = new Dictionary<long, string>();
        menacesObj = null;
        try
        {
            menacesObj = services.ExecQuery("SELECT * FROM MSFT_MpThreat");
            foreach (dynamic menace in (dynamic)menacesObj)
            {
                try
                {
                    var id = Convert.ToInt64(menace.ThreatID, CultureInfo.InvariantCulture);
                    var nom = (string?)menace.ThreatName;
                    if (!string.IsNullOrWhiteSpace(nom))
                    {
                        noms[id] = nom;
                    }
                }
                catch (Exception)
                {
                }
                finally
                {
                    Liberer(menace);
                }
            }
        }
        catch (Exception)
        {
        }

        return noms;
    }

    private static bool RessourceSousDossier(dynamic detection, string dossierAlmapro)
    {
        try
        {
            var ressources = detection.Resources;
            if (ressources is null)
            {
                return false;
            }

            foreach (var brut in ressources)
            {
                var texte = brut as string ?? brut?.ToString();
                if (AnalyseAlmaPro.RessourceSousDossier(texte, dossierAlmapro))
                {
                    return true;
                }
            }
        }
        catch (Exception)
        {
        }

        return false;
    }

    private static DateTimeOffset? LireDate(dynamic detection)
    {
        try
        {
            var brut = detection.InitialDetectionTime;
            if (brut is DateTime dt)
            {
                return new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Utc));
            }

            if (brut is DateTimeOffset dto)
            {
                return dto;
            }

            var texte = brut as string ?? brut?.ToString();
            if (string.IsNullOrWhiteSpace(texte))
            {
                return null;
            }

            var dmtf = ParserDateDmtf(texte);
            if (dmtf is not null)
            {
                return dmtf;
            }

            if (DateTimeOffset.TryParse(texte, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset lu))
            {
                return lu;
            }
        }
        catch (Exception)
        {
        }

        return null;
    }

    /// <summary>
    /// Date WMI au format DMTF : AAAAMMJJHHMMSS.mmmmmm±OOO.
    /// </summary>
    internal static DateTimeOffset? ParserDateDmtf(string? texte)
    {
        if (texte is null || texte.Length != 25 || texte[14] != '.' || texte[21] is not ('+' or '-'))
        {
            return null;
        }

        for (var i = 0; i < texte.Length; i++)
        {
            if (i is 14 or 21)
            {
                continue;
            }

            if (texte[i] is < '0' or > '9')
            {
                return null;
            }
        }

        if (!EssayerEntier(texte, 0, 4, out var annee)
            || !EssayerEntier(texte, 4, 2, out var mois)
            || !EssayerEntier(texte, 6, 2, out var jour)
            || !EssayerEntier(texte, 8, 2, out var heure)
            || !EssayerEntier(texte, 10, 2, out var minute)
            || !EssayerEntier(texte, 12, 2, out var seconde)
            || !EssayerEntier(texte, 15, 6, out var microsecondes)
            || !EssayerEntier(texte, 22, 3, out var decalageMinutes)
            || decalageMinutes is < 0 or > 840)
        {
            return null;
        }

        try
        {
            var local = new DateTime(annee, mois, jour, heure, minute, seconde, DateTimeKind.Unspecified)
                .AddTicks(microsecondes * 10L);
            var signe = texte[21] == '-' ? -1 : 1;
            return new DateTimeOffset(local, TimeSpan.FromMinutes(signe * decalageMinutes));
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool EssayerEntier(string texte, int debut, int longueur, out int valeur)
    {
        valeur = 0;
        for (var i = 0; i < longueur; i++)
        {
            valeur = (valeur * 10) + (texte[debut + i] - '0');
        }

        return true;
    }

    private static void Liberer(object? objet)
    {
        if (objet is not null && Marshal.IsComObject(objet))
        {
            try
            {
                Marshal.ReleaseComObject(objet);
            }
            catch (Exception)
            {
            }
        }
    }
}
