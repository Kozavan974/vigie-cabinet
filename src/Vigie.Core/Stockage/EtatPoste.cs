namespace Vigie.Core.Stockage;

public sealed class EtatPoste
{
    public int Schema { get; set; } = 1;

    public string Role { get; set; } = "posteCabinet";

    public string RoleDetecte { get; set; } = "posteCabinet";

    public bool HorsDuCabinet { get; set; }

    public string NomPoste { get; set; } = "";

    public string ModeAffichage { get; set; } = "simple";

    public bool NePasDeranger { get; set; }

    public bool? ServeurAussiPosteDeTravail { get; set; }

    public CabinetEtat Cabinet { get; set; } = new();

    public AppairageEtat Appairage { get; set; } = new();

    public FenetreAppairageEtat FenetreAppairage { get; set; } = new();

    public SecretsEtat Secrets { get; set; } = new();

    public ProtectionEtat Protection { get; set; } = new();

    public TachesEtat Taches { get; set; } = new();

    public string? DerniereVersionAlmaproServeur { get; set; }

    public string? DernierServeurHeureNtp { get; set; }

    /// <summary>
    /// Version d’AlmaPro vue en même temps que le dernier <c>ntp/server</c> non vide.
    /// Absente sur un ancien fichier d’état.
    /// </summary>
    public string? DerniereVersionAlmaproNtp { get; set; }

    /// <summary>
    /// Port MySQL transmis par le serveur. Absent tant qu’aucune valeur n’a été reçue.
    /// </summary>
    public int? PortMysqlServeur { get; set; }

    public PlanReseauEtat PlanReseau { get; set; } = new();

    /// <summary>
    /// Absent au premier démarrage. Ensuite, <c>arretPropre</c> indique si le
    /// service s’est arrêté normalement.
    /// </summary>
    public ServiceEtat? Service { get; set; }

    public VerificationInstallationEtat? VerificationInstallation { get; set; }

    public static EtatPoste CreerDefaut() => new();

    public bool EstValide()
    {
        if (Schema != 1)
        {
            return false;
        }

        if (!NomsSchema.EstRole(Role) || !NomsSchema.EstRole(RoleDetecte))
        {
            return false;
        }

        if (Cabinet is null || Appairage is null || FenetreAppairage is null ||
            Secrets is null || Protection is null || Taches is null || PlanReseau is null)
        {
            return false;
        }

        if (PlanReseau.Appareils.Count > 200)
        {
            return false;
        }

        return Cabinet.SeuilsDisqueGo is not null
            && Cabinet.AncienneteSauvegardeJours is not null
            && Cabinet.ContactMaintenance is not null
            && Cabinet.ReveilProgramme is not null
            && Cabinet.Extinction is not null
            && Cabinet.AlertesEmail is not null
            && Secrets.MotDePasseMessagerie is not null
            && Secrets.CodeProtection is not null
            && Secrets.VerificateurSrp is not null
            && Secrets.CleHmacCopies is not null
            && Secrets.CodeCabinet is not null;
    }
}

public sealed class CabinetEtat
{
    public string NomCabinet { get; set; } = "";

    public string IdentifiantCabinet { get; set; } = "";

    public string Fuseau { get; set; } = TimeZoneInfo.Local.Id;

    public bool MasquerNomsRapport { get; set; } = true;

    public SeuilsDisque SeuilsDisqueGo { get; set; } = new();

    public SeuilsSauvegarde AncienneteSauvegardeJours { get; set; } = new();

    public bool TelechargerPannesConnues { get; set; } = true;

    public string MisesAJour { get; set; } = "automatique";

    public string CanalMiseAJour { get; set; } = "Stable";

    public bool TestsInternet { get; set; } = true;

    public bool EssaiComptesSansMotDePasse { get; set; }

    public ContactMaintenance ContactMaintenance { get; set; } = new();

    public ReveilProgramme ReveilProgramme { get; set; } = new();

    public ExtinctionEtat Extinction { get; set; } = new();

    public string? HeuresHabituelles { get; set; }

    public List<string> PostesAlerte { get; set; } = [];

    public AlertesEmail AlertesEmail { get; set; } = new();

    public string? DossierSauvegardeAlmapro { get; set; }

    public int ConservationRapportsMois { get; set; } = 12;
}

public sealed class SeuilsDisque
{
    public int Surveiller { get; set; } = 10;

    public int Probleme { get; set; } = 3;
}

public sealed class SeuilsSauvegarde
{
    public int Surveiller { get; set; } = 1;

    public int Probleme { get; set; } = 3;
}

public sealed class ContactMaintenance
{
    public string Nom { get; set; } = "";

    public string Telephone { get; set; } = "";

    public string Email { get; set; } = "";
}

public sealed class ReveilProgramme
{
    public bool Actif { get; set; }

    public List<string> Jours { get; set; } = [];

    public string? Heure { get; set; }
}

public sealed class ExtinctionEtat
{
    public bool Active { get; set; }

    public Dictionary<string, string> Grille { get; set; } = new(StringComparer.Ordinal);

    public bool EteindreServeur { get; set; }

    public bool ExclurePostesADistance { get; set; } = true;
}

public sealed class AlertesEmail
{
    public bool Actives { get; set; }

    public bool RelaisPostesAlerte { get; set; }

    public int DelaiMinutes { get; set; } = 15;

    public bool ProblemeResolu { get; set; }

    public List<string> Destinataires { get; set; } = [];

    public string? ServeurEnvoi { get; set; }

    public int? Port { get; set; }

    public string? Utilisateur { get; set; }
}

public sealed class AppairageEtat
{
    public bool Relie { get; set; }

    public string? NomWindowsServeur { get; set; }

    /// <summary>
    /// Hôte ou adresse IP du serveur (sans port), pour reconnexion et postes à distance.
    /// </summary>
    public string? AdresseServeur { get; set; }

    public string? EmpreinteAutorite { get; set; }

    public string? EmpreinteCertificatPoste { get; set; }

    public DateTimeOffset? FinCertificatPoste { get; set; }
}

public sealed class FenetreAppairageEtat
{
    public bool Ouverte { get; set; }

    public DateTimeOffset? Fin { get; set; }

    public int Essais { get; set; }
}

public sealed class SecretsEtat
{
    public SecretPresent MotDePasseMessagerie { get; set; } = new();

    public CodeProtectionEtat CodeProtection { get; set; } = new();

    public SecretPresent VerificateurSrp { get; set; } = new();

    public SecretPresent CleHmacCopies { get; set; } = new();

    public SecretPresent CodeCabinet { get; set; } = new();
}

public sealed class SecretPresent
{
    public bool Present { get; set; }

    public string? Reference { get; set; }
}

public sealed class CodeProtectionEtat
{
    public bool Actif { get; set; }

    public string? Detenteur { get; set; }

    public int Iterations { get; set; } = 600_000;

    public bool ReparationsSimplesProtegees { get; set; }

    public string? ReferenceEmpreinte { get; set; }
}

public sealed class ProtectionEtat
{
    public int Echecs { get; set; }

    public DateTimeOffset? AttenteJusqua { get; set; }

    public DateTimeOffset? ReinitialisationDemandeeLe { get; set; }
}

public sealed class TachesEtat
{
    public TacheEtat ControlesLegers { get; set; } = new();

    public TacheEtat ControlesLourds { get; set; } = new();

    public TacheEtat PannesConnues { get; set; } = new();

    public TacheEtat MesureTailles { get; set; } = new();

    public TacheEtat MiseAJour { get; set; } = new();

    public TacheEtat CopiesConfiguration { get; set; } = new();

    public TacheEtat ReveilProgramme { get; set; } = new();

    public TacheEtat ExtinctionProgrammee { get; set; } = new();
}

public sealed class TacheEtat
{
    public DateTimeOffset? DerniereReussite { get; set; }
}

public sealed class ServiceEtat
{
    public bool ArretPropre { get; set; }
}

public sealed class VerificationInstallationEtat
{
    public bool Ok { get; set; }

    public DateTimeOffset? Horodatage { get; set; }

    public List<PointVerificationEtat> Points { get; set; } = [];
}

public sealed class PointVerificationEtat
{
    public string Cle { get; set; } = "";

    public string Niveau { get; set; } = "enOrdre";
}

public sealed class PlanReseauEtat
{
    public List<AppareilPlan> Appareils { get; set; } = [];
}

public sealed class AppareilPlan
{
    public string AdresseMaterielle { get; set; } = "";

    public string Nom { get; set; } = "";

    public bool Masque { get; set; }

    public PositionPlan Position { get; set; } = new();
}

public sealed class PositionPlan
{
    public int X { get; set; }

    public int Y { get; set; }
}
