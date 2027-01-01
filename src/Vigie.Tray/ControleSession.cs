using Vigie.Core;
using Vigie.Core.Almapro;
using Vigie.Core.Faits;

namespace Vigie.Tray;

/// <summary>
/// Contrôles de session NET-08 et NET-09, droits de la personne connectée.
/// </summary>
internal static class ControleSession
{
    public static Dictionary<string, object?> Executer(string code)
    {
        return code switch
        {
            "NET-08" => ExecuterNet08(),
            "NET-09" => ExecuterNet09(),
            _ => Reponse(code, Niveau.NonVerifie, new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["cas"] = "inconnu",
            }),
        };
    }

    private static Dictionary<string, object?> ExecuterNet08()
    {
        var medical = new LecteurMedicalProject().LireDepuisDossierWindows();
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (medical.FichierIllisible || string.IsNullOrWhiteSpace(medical.CheminReseau))
        {
            details["cas"] = "cheminVide";
            details["cheminReseauVide"] = true;
            return Reponse("NET-08", Niveau.NonVerifie, details);
        }

        var lecteur = new LecteurFichiersAlmaPro();
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var param = lecteur.LireParamPrescription(Path.Combine(windows, "paramprescription.ini"));
        var cheminMed = param.EstLu ? param.Valeur?.CheminMed : null;
        var medAbsent = string.IsNullOrWhiteSpace(cheminMed);
        details["cheminMedAbsent"] = medAbsent;
        details["cheminReseauVide"] = false;

        var alma = SonderBorne(medical.CheminReseau);
        details["accesCheminReseauOk"] = alma.Ok;
        if (!string.IsNullOrWhiteSpace(alma.CodeWindows))
        {
            details["codeErreurCheminReseau"] = alma.CodeWindows;
        }

        var medOk = true;
        if (!medAbsent)
        {
            var med = SonderBorne(cheminMed);
            medOk = med.Ok;
            details["accesCheminMedOk"] = med.Ok;
            if (!string.IsNullOrWhiteSpace(med.CodeWindows))
            {
                details["codeErreurCheminMed"] = med.CodeWindows;
            }
        }
        else
        {
            details["accesCheminMedOk"] = true;
        }

        if (!alma.Ok || !medOk)
        {
            details["cas"] = "acces";
            return Reponse("NET-08", Niveau.Probleme, details);
        }

        details["cas"] = "ok";
        return Reponse("NET-08", Niveau.EnOrdre, details);
    }

    private static Dictionary<string, object?> ExecuterNet09()
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var copie = Path.Combine(local, "VirtualStore", "Windows", "MedicalProject.ini");
        var lecteur = new LecteurMedicalProject();
        if (!File.Exists(copie))
        {
            details["copiePresente"] = false;
            details["cas"] = "absente";
            return Reponse("NET-09", Niveau.EnOrdre, details);
        }

        var lecture = lecteur.LireFichier(copie);
        details["copiePresente"] = lecture.FichierPresent && !lecture.FichierIllisible;
        if (!string.IsNullOrWhiteSpace(lecture.ServerName))
        {
            details["serverName"] = lecture.ServerName;
        }

        if (!string.IsNullOrWhiteSpace(lecture.CheminReseau))
        {
            details["cheminReseau"] = lecture.CheminReseau;
        }

        if (!string.IsNullOrWhiteSpace(lecture.Version))
        {
            details["version"] = lecture.Version;
        }

        details["cas"] = "lue";
        return Reponse("NET-09", Niveau.EnOrdre, details);
    }

    private static LectureRacinePartage SonderBorne(string? racine)
    {
        var garde = new GardeCheminsAlmaPro();
        if (!string.IsNullOrWhiteSpace(racine) && garde.Evaluer(racine) is not null)
        {
            return new LectureRacinePartage { Ok = false, CodeWindows = "0x80070005" };
        }

        return SondeRacinePartage.SonderBorne(racine);
    }

    private static Dictionary<string, object?> Reponse(
        string code,
        Niveau niveau,
        Dictionary<string, object?> details) =>
        new(StringComparer.Ordinal)
        {
            ["code"] = code,
            ["niveau"] = NomsSchema.De(niveau),
            ["aVerifierSurLePoste"] = false,
            ["details"] = details,
        };
}
