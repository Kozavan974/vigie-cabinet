namespace Vigie.Service.Installation;

public sealed class DemandeDesinstallation
{
    public required string DossierProgramme { get; init; }

    public required string RacineDonnees { get; init; }

    public string DossierMisDeCote { get; init; } = LimitesInstallation.DossierMisDeCoteParDefaut;

    public string DossierRapports { get; init; } = LimitesInstallation.DossierRapportsParDefaut;

    public ChoixFichiersMisDeCote ChoixFichiers { get; init; } = ChoixFichiersMisDeCote.Garder;

    /// <summary>Paramètre /PROTECTION= prévu ; le code de protection n’est pas encore vérifié.</summary>
    public string? CodeProtection { get; init; }

    public bool ProtectionActive { get; init; }

    /// <summary>
    /// Faux quand Inno Setup retire ensuite le dossier du programme.
    /// Vrai dans le test « aucune trace ».
    /// </summary>
    public bool SupprimerDossierProgrammes { get; init; } = true;

    /// <summary>Délai d’attente de la fermeture propre de l’icône et de la fenêtre.</summary>
    public TimeSpan DelaiFermeture { get; init; } = FermetureProgrammesVigie.DelaiParDefaut;
}
