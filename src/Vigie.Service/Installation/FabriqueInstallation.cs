using Vigie.Core;
using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Vigie.Service.Reseau;

namespace Vigie.Service.Installation;

/// <summary>
/// Adaptateurs Windows réels pour --installer et --desinstaller.
/// </summary>
public sealed class FabriqueInstallation
{
    public required MoteurInstallation Installation { get; init; }

    public required MoteurDesinstallation Desinstallation { get; init; }

    public required RelieurCabinet Relieur { get; init; }

    public required IElevationProcessus Elevation { get; init; }

    public required IGestionnaireServiceWindows Service { get; init; }

    public required IGestionnaireFichiersMisDeCote MisDeCote { get; init; }

    public required IMagasinClesEcdsa Cles { get; init; }

    public required IGestionnaireAcl Acl { get; init; }

    public static FabriqueInstallation CreerProduction(string dossierProgramme, string racineDonnees)
    {
        var elevation = new ElevationProcessusWindows();
        var ports = new DetecteurPortsVigie();
        var acl = new GestionnaireAclWindows();
        var service = new GestionnaireServiceWindows();
        var icone = new InscriptionIconeSessionWindows();
        var raccourci = new RaccourciMenuDemarrerWindows();
        var pareFeu = new GestionnairePareFeuWindows();
        var cles = new MagasinClesCng();
        var signature = new SignatureProgrammesWindows();
        var ecoute = new SondeEcoutePorts();
        var canal = new SondeCanalNomme();
        var misDeCote = new GestionnaireFichiersMisDeCoteWindows(
            Path.Combine(racineDonnees, "mis-de-cote"),
            LimitesInstallation.DossierMisDeCoteParDefaut,
            acl);
        var notifier = new NotifierDesinstallationWindows(racineDonnees, cles);

        var installation = new MoteurInstallation(
            elevation,
            ports,
            acl,
            service,
            icone,
            raccourci,
            pareFeu,
            cles,
            TimeProvider.System,
            magasin => new VerificationInstallation(
                service,
                acl,
                signature,
                pareFeu,
                ecoute,
                icone,
                canal,
                TimeProvider.System,
                IdentiteFabricationVigie.Production.EstVersionDeTest,
                dossierProgramme,
                magasin.Racine,
                TimeSpan.FromSeconds(15)));

        var desinstallation = new MoteurDesinstallation(
            elevation,
            service,
            icone,
            raccourci,
            pareFeu,
            cles,
            misDeCote,
            notifier,
            acl);

        return new FabriqueInstallation
        {
            Installation = installation,
            Desinstallation = desinstallation,
            Relieur = new RelieurCabinet(cles, service),
            Elevation = elevation,
            Service = service,
            MisDeCote = misDeCote,
            Cles = cles,
            Acl = acl,
        };
    }
}
