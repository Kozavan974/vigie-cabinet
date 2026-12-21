using System.Globalization;
using System.Text.Json;
using Vigie.Core;
using Vigie.Core.Canal;
using Vigie.Core.Stockage;

namespace Vigie.Service.Canal;

internal static class TraitementDemandes
{
    private static readonly HashSet<string> ActionsAdmin = new(StringComparer.Ordinal)
    {
        "fw.add_almapro_rule",
        "defender.add_almapro_exclusions",
        "net.set_private",
        "net.enable_discovery",
        "net.disable_password_sharing",
        "smb.apply_almapro_settings",
        "fw.enable_file_sharing",
        "fw.allow_ping_check",
        "power.enable_wake",
        "card.set_aside_galss",
        "time.set_cabinet_timezone",
        "tsn.set_private",
        "fw.allow_remote_post",
    };

    public static bool SchemaValide(EnveloppeCanal demande)
    {
        if (demande.ReponseA is not null)
        {
            return false;
        }

        return demande.Type switch
        {
            TypesCanal.EtatLire => true,
            TypesCanal.PostesLire => true,
            TypesCanal.VerificationLancer => SchemaVerification(demande.Donnees),
            TypesCanal.ReparationAdmin => SchemaReparationAdmin(demande.Donnees),
            TypesCanal.ExtinctionDecision => SchemaExtinction(demande.Donnees),
            _ => false,
        };
    }

    public static EnveloppeCanal Repondre(
        EnveloppeCanal demande,
        IdentiteAppelant identite,
        uint sessionConnexion,
        ISondeElevation elevation,
        nint handleCanal,
        EtatPoste? etat)
    {
        if (TypesCanal.EstNiveau3(demande.Type))
        {
            if (identite.EstIcone)
            {
                return Echec(demande, MotifsCanal.Refuse);
            }

            if (!elevation.JetonEleve(handleCanal))
            {
                return Echec(demande, MotifsCanal.NonEleve);
            }

            return Echec(demande, MotifsCanal.Refuse);
        }

        if (TypesCanal.EstActionSession(demande.Type))
        {
            var sessionActuelle = identite.Session;
            if (sessionActuelle != sessionConnexion)
            {
                return Echec(demande, MotifsCanal.HorsSession);
            }

            return Echec(demande, MotifsCanal.Refuse);
        }

        if (demande.Type == TypesCanal.VerificationLancer)
        {
            return Succes(demande, TypesCanal.VerificationLancerReponse);
        }

        if (demande.Type == TypesCanal.PostesLire)
        {
            return ReponsePostes(demande, etat);
        }

        return ReponseEtat(demande, etat);
    }

    private static bool SchemaVerification(JsonElement donnees)
    {
        if (!donnees.TryGetProperty("portee", out var portee) || portee.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var nom = portee.GetString();
        if (nom is not ("cePoste" or "groupe" or "poste" or "cabinet"))
        {
            return false;
        }

        if (!donnees.TryGetProperty("reveillerAbsents", out var reveiller) ||
            reveiller.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return false;
        }

        return true;
    }

    private static bool SchemaReparationAdmin(JsonElement donnees)
    {
        if (!donnees.TryGetProperty("action", out var action) || action.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var nom = action.GetString();
        if (nom is null || !ActionsAdmin.Contains(nom))
        {
            return false;
        }

        return donnees.TryGetProperty("confirmation", out var confirmation) && confirmation.ValueKind == JsonValueKind.True;
    }

    private static bool SchemaExtinction(JsonElement donnees)
    {
        if (!donnees.TryGetProperty("choix", out var choix) || choix.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        return choix.GetString() is "maintenant" or "reporter" or "pasCeSoir";
    }

    private static EnveloppeCanal ReponseEtat(EnveloppeCanal demande, EtatPoste? etat)
    {
        var nom = NomPoste(etat);
        var role = Role(etat);
        var nomCabinet = etat?.Cabinet?.NomCabinet ?? "";

        var donnees = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["ok"] = true,
            ["nomPoste"] = nom,
            ["nomCabinet"] = nomCabinet,
            ["role"] = role,
            ["versionVigie"] = VersionVigie.Courante,
            ["badge"] = "aucun",
            ["phraseBadge"] = "accueil.tout_va_bien",
            ["serviceJoignable"] = true,
        });
        return EnveloppeCanal.Reponse(TypesCanal.EtatLireReponse, demande.Id, donnees);
    }

    private static EnveloppeCanal ReponsePostes(EnveloppeCanal demande, EtatPoste? etat)
    {
        var poste = new Dictionary<string, object?>
        {
            ["nomPoste"] = NomPoste(etat),
            ["etat"] = "allume",
            ["sessionOuverte"] = true,
            ["nomSession"] = null,
            ["dernierContact"] = FormaterHorodatage(DateTimeOffset.Now),
        };

        var donnees = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["ok"] = true,
            ["postes"] = new object[] { poste },
        });
        return EnveloppeCanal.Reponse(TypesCanal.PostesLireReponse, demande.Id, donnees);
    }

    private static string NomPoste(EtatPoste? etat)
    {
        var nom = etat?.NomPoste;
        return string.IsNullOrWhiteSpace(nom) ? Environment.MachineName : nom;
    }

    private static string Role(EtatPoste? etat)
    {
        var role = etat?.Role;
        return NomsSchema.EstRole(role) ? role! : "posteCabinet";
    }

    private static string FormaterHorodatage(DateTimeOffset valeur)
    {
        var tronque = new DateTimeOffset(
            valeur.Year,
            valeur.Month,
            valeur.Day,
            valeur.Hour,
            valeur.Minute,
            valeur.Second,
            valeur.Offset);
        return tronque.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
    }

    private static EnveloppeCanal Succes(EnveloppeCanal demande, string type)
    {
        var donnees = JsonSerializer.SerializeToElement(new Dictionary<string, object?> { ["ok"] = true });
        return EnveloppeCanal.Reponse(type, demande.Id, donnees);
    }

    private static EnveloppeCanal Echec(EnveloppeCanal demande, string motif)
    {
        var donnees = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["ok"] = false,
            ["motif"] = motif,
        });
        return EnveloppeCanal.Reponse(TypesCanal.TypeReponse(demande.Type), demande.Id, donnees);
    }
}
