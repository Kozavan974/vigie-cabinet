namespace Vigie.Core;

/// <summary>
/// Correspondance exacte avec la liste fermée de docs/architecture/stockage.md
/// et de protocole.md : enOrdre, information, aSurveiller, probleme, nonVerifie,
/// sansObjet, aVerifierSurLePoste. « Ne concerne pas ce poste » est le texte
/// d'affichage de sansObjet, pas une valeur du schéma.
/// </summary>
public static class NomsSchema
{
    public static string De(Niveau niveau) => niveau switch
    {
        Niveau.EnOrdre => "enOrdre",
        Niveau.Information => "information",
        Niveau.ASurveiller => "aSurveiller",
        Niveau.Probleme => "probleme",
        Niveau.NonVerifie => "nonVerifie",
        Niveau.SansObjet => "sansObjet",
        Niveau.AVerifierSurLePoste => "aVerifierSurLePoste",
        _ => throw new ArgumentOutOfRangeException(nameof(niveau), niveau, null),
    };

    public static string De(Contexte contexte) => contexte switch
    {
        Contexte.Service => "service",
        Contexte.Session => "session",
        _ => throw new ArgumentOutOfRangeException(nameof(contexte), contexte, null),
    };

    public static string De(Groupe groupe) => groupe switch
    {
        Groupe.AlmaPro => "almapro",
        Groupe.Teleservices => "dmp",
        Groupe.Bcb => "bcb",
        Groupe.Reseau => "reseau",
        Groupe.Cartes => "cartes",
        Groupe.Securite => "securite",
        Groupe.Sauvegarde => "sauvegarde",
        Groupe.Systeme => "systeme",
        _ => throw new ArgumentOutOfRangeException(nameof(groupe), groupe, null),
    };

    public static bool TryRole(string? nom, out RolePoste role)
    {
        switch (nom)
        {
            case "serveur":
                role = RolePoste.Serveur;
                return true;
            case "posteCabinet":
                role = RolePoste.PosteCabinet;
                return true;
            case "posteADistance":
                role = RolePoste.PosteADistance;
                return true;
            case "posteAccesDistant":
                role = RolePoste.PosteAccesDistant;
                return true;
            case "posteUnique":
                role = RolePoste.PosteUnique;
                return true;
            default:
                role = RolePoste.Aucun;
                return false;
        }
    }

    public static bool TryNiveau(string? nom, out Niveau niveau)
    {
        switch (nom)
        {
            case "enOrdre":
                niveau = Niveau.EnOrdre;
                return true;
            case "information":
                niveau = Niveau.Information;
                return true;
            case "aSurveiller":
                niveau = Niveau.ASurveiller;
                return true;
            case "probleme":
                niveau = Niveau.Probleme;
                return true;
            case "nonVerifie":
                niveau = Niveau.NonVerifie;
                return true;
            case "sansObjet":
                niveau = Niveau.SansObjet;
                return true;
            case "aVerifierSurLePoste":
                niveau = Niveau.AVerifierSurLePoste;
                return true;
            default:
                niveau = Niveau.NonVerifie;
                return false;
        }
    }

    public static bool TryContexte(string? nom, out Contexte contexte)
    {
        switch (nom)
        {
            case "service":
                contexte = Contexte.Service;
                return true;
            case "session":
                contexte = Contexte.Session;
                return true;
            default:
                contexte = Contexte.Service;
                return false;
        }
    }

    public static bool EstRole(string? nom) => nom is
        "serveur" or "posteCabinet" or "posteADistance" or "posteAccesDistant" or "posteUnique";
}
