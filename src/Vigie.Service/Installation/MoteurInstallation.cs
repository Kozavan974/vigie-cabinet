using System.Text;
using Vigie.Core;
using Vigie.Core.Protocole;
using Vigie.Core.Securite;
using Vigie.Core.Stockage;
using Vigie.Service.Reseau;

namespace Vigie.Service.Installation;

/// <summary>
/// Moteur d’installation invocable plus tard par --installer (J1.7b).
/// </summary>
public sealed class MoteurInstallation
{
    private readonly IElevationProcessus _elevation;
    private readonly IDetecteurPortsVigie _ports;
    private readonly IGestionnaireAcl _acl;
    private readonly IGestionnaireServiceWindows _service;
    private readonly IInscriptionIconeSession _icone;
    private readonly IRaccourciMenuDemarrer _raccourci;
    private readonly IGestionnairePareFeu _pareFeu;
    private readonly IMagasinClesEcdsa _magasinCles;
    private readonly TimeProvider _horloge;
    private readonly Func<MagasinVigie, VerificationInstallation> _fabriqueVerification;
    private readonly List<string> _etapes = [];

    public MoteurInstallation(
        IElevationProcessus elevation,
        IDetecteurPortsVigie ports,
        IGestionnaireAcl acl,
        IGestionnaireServiceWindows service,
        IInscriptionIconeSession icone,
        IRaccourciMenuDemarrer raccourci,
        IGestionnairePareFeu pareFeu,
        IMagasinClesEcdsa magasinCles,
        TimeProvider horloge,
        Func<MagasinVigie, VerificationInstallation> fabriqueVerification)
    {
        _elevation = elevation;
        _ports = ports;
        _acl = acl;
        _service = service;
        _icone = icone;
        _raccourci = raccourci;
        _pareFeu = pareFeu;
        _magasinCles = magasinCles;
        _horloge = horloge;
        _fabriqueVerification = fabriqueVerification;
    }

    public IReadOnlyList<string> Etapes => _etapes;

    public ResultatInstallation Executer(DemandeInstallation demande)
    {
        ArgumentNullException.ThrowIfNull(demande);
        _etapes.Clear();
        string? secrets = null;
        var relockerSecrets = false;

        try
        {
            return ExecuterInterne(demande, ref secrets, ref relockerSecrets);
        }
        catch (Exception)
        {
            _etapes.Add("interrompu");
            return Echec("interrompu");
        }
        finally
        {
            if (relockerSecrets && secrets is not null && Directory.Exists(secrets))
            {
                try
                {
                    _acl.AppliquerSecrets(secrets);
                }
                catch (Exception)
                {
                }
            }
        }
    }

    private ResultatInstallation ExecuterInterne(
        DemandeInstallation demande,
        ref string? secrets,
        ref bool relockerSecrets)
    {
        if (!_elevation.EstEleve())
        {
            _etapes.Add("refusNonEleve");
            return Echec("nonEleve");
        }

        _etapes.Add("elevation");

        if (!NomsSchema.EstRole(demande.Role))
        {
            return Echec("roleInvalide");
        }

        if (!string.IsNullOrWhiteSpace(demande.NomPoste) && !ValidationNomPoste.EstValide(demande.NomPoste))
        {
            return Echec("nomPosteInvalide");
        }

        var serveur = demande.Role == "serveur";
        if (serveur)
        {
            var portsLibres = _ports.TcpLibre(LimitesProtocole.PortTcp) && _ports.UdpLibre(LimitesProtocole.PortUdp);
            if (!portsLibres)
            {
                var etatService = _service.LireEtat();
                if (etatService.Existe && etatService.EnMarche)
                {
                    _etapes.Add("portsVigie");
                    try
                    {
                        _service.Arreter();
                    }
                    catch (Exception)
                    {
                    }

                    portsLibres = _ports.TcpLibre(LimitesProtocole.PortTcp) && _ports.UdpLibre(LimitesProtocole.PortUdp);
                }

                if (!portsLibres)
                {
                    _etapes.Add("portsOccupes");
                    return Echec("portsOccupes");
                }
            }

            _etapes.Add("portsLibres");
        }

        Directory.CreateDirectory(demande.DossierProgramme);
        Directory.CreateDirectory(demande.RacineDonnees);
        _acl.AppliquerProgramme(demande.DossierProgramme);
        _acl.AppliquerDonnees(demande.RacineDonnees);
        secrets = Path.Combine(demande.RacineDonnees, "secrets");
        Directory.CreateDirectory(secrets);
        // L'installateur tourne en administrateur, pas en SYSTEM. Le dossier secrets
        // doit rester accessible jusqu'a l'ecriture des secrets, y compris lors d'une
        // nouvelle tentative apres un essai interrompu.
        _acl.RouvrirSecrets(secrets);
        relockerSecrets = true;
        _etapes.Add("acl");

        var magasin = MagasinVigie.Ouvrir(demande.RacineDonnees, horloge: _horloge);
        if (!magasin.MettreAJourEtat(etat =>
            {
                etat.Role = demande.Role;
                etat.RoleDetecte = demande.RoleDetecte;
                etat.NomPoste = string.IsNullOrWhiteSpace(demande.NomPoste)
                    ? Environment.MachineName
                    : demande.NomPoste.Trim();
                etat.Cabinet.NomCabinet = demande.NomCabinet.Trim();
                etat.Cabinet.Fuseau = string.IsNullOrWhiteSpace(demande.Fuseau)
                    ? TimeZoneInfo.Local.Id
                    : demande.Fuseau;
                etat.Cabinet.DossierSauvegardeAlmapro = demande.DossierSauvegardeAlmapro;
                etat.ServeurAussiPosteDeTravail = demande.ServeurAussiPosteDeTravail;
                etat.Appairage.AdresseServeur = demande.AdresseServeur;
            }))
        {
            return Echec("etat");
        }

        _etapes.Add("etat");

        string? codeCabinet = null;
        if (serveur)
        {
            var autorite = new AutoriteCabinet(
                magasin.DossierAutorite,
                _magasinCles,
                _horloge);
            if (autorite.Existe)
            {
                var octets = magasin.Secrets.Lire(
                    LimitesProtocole.ReferenceCodeCabinet,
                    LimitesProtocole.UsageCodeCabinet);
                if (octets is null || octets.Length == 0)
                {
                    _etapes.Add("codeCabinetIllisible");
                    return Echec("codeCabinetIllisible");
                }

                codeCabinet = Encoding.UTF8.GetString(octets);
                magasin.MettreAJourEtat(courantExistant =>
                {
                    courantExistant.Cabinet.IdentifiantCabinet = IdentifiantCabinet.Calculer(
                        demande.NomCabinet,
                        autorite.EmpreinteAutorite());
                });
            }
            else
            {
                var creation = autorite.Creer(demande.NomCabinet, magasin);
                if (!creation.Ok)
                {
                    return Echec("autorite");
                }

                codeCabinet = creation.CodeCabinet;
                magasin.MettreAJourEtat(courant =>
                {
                    courant.Cabinet.IdentifiantCabinet = IdentifiantCabinet.Calculer(
                        demande.NomCabinet,
                        creation.EmpreinteAutorite);
                });
            }

            var fenetre = new FenetreAppairageService(magasin, _pareFeu, _horloge);
            fenetre.OuvrirInstallation();
            _pareFeu.AppliquerReglesPermanentes([]);
            _etapes.Add("autoritePareFeu");
        }

        if (EnumerationDossierVigie.ContientFichierPfx(demande.RacineDonnees))
        {
            return Echec("pfxInterdit");
        }

        _acl.AppliquerSecrets(secrets);
        relockerSecrets = false;
        _etapes.Add("secrets");

        _service.CreerEtConfigurer(demande.CheminService);
        _service.Demarrer();
        _etapes.Add("service");

        _icone.Inscrire(demande.CheminTray);
        _raccourci.Creer(demande.CheminApp);
        DemarrerIcone(demande.CheminTray);
        _etapes.Add("icone");

        var verification = _fabriqueVerification(magasin);
        var resultatVerif = verification.Executer(magasin.Etat);
        verification.Consigner(magasin, resultatVerif);
        _etapes.Add("verification");

        return new ResultatInstallation
        {
            Ok = resultatVerif.Ok,
            Motif = resultatVerif.Ok ? null : "verification",
            CodeCabinet = codeCabinet,
            Verification = resultatVerif,
            Etapes = _etapes.ToArray(),
        };
    }

    private static void DemarrerIcone(string cheminTray)
    {
        if (!File.Exists(cheminTray))
        {
            return;
        }

        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = cheminTray,
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(cheminTray) ?? "",
            });
        }
        catch (Exception)
        {
        }
    }

    private ResultatInstallation Echec(string motif) => new()
    {
        Ok = false,
        Motif = motif,
        Etapes = _etapes.ToArray(),
    };
}
