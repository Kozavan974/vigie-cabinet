using Vigie.Core;
using Vigie.Core.Protocole;
using Vigie.Core.Stockage;
using Vigie.Service.Reseau;

namespace Vigie.Service.Installation;

/// <summary>
/// Les 6 vérifications de la section 4. Travail léger : aucun journal Windows.
/// </summary>
public sealed class VerificationInstallation
{
    private readonly IGestionnaireServiceWindows _service;
    private readonly IGestionnaireAcl _acl;
    private readonly ISignatureProgrammes _signature;
    private readonly IGestionnairePareFeu _pareFeu;
    private readonly ISondeEcoutePorts _ecoute;
    private readonly IInscriptionIconeSession _icone;
    private readonly ISondeCanalNomme _canal;
    private readonly TimeProvider _horloge;
    private readonly bool _estVersionDeTest;
    private readonly string _dossierProgramme;
    private readonly string _racineDonnees;
    private readonly TimeSpan _attenteEcouteReseau;

    public VerificationInstallation(
        IGestionnaireServiceWindows service,
        IGestionnaireAcl acl,
        ISignatureProgrammes signature,
        IGestionnairePareFeu pareFeu,
        ISondeEcoutePorts ecoute,
        IInscriptionIconeSession icone,
        ISondeCanalNomme canal,
        TimeProvider horloge,
        bool estVersionDeTest,
        string dossierProgramme,
        string racineDonnees,
        TimeSpan? attenteEcouteReseau = null)
    {
        _service = service;
        _acl = acl;
        _signature = signature;
        _pareFeu = pareFeu;
        _ecoute = ecoute;
        _icone = icone;
        _canal = canal;
        _horloge = horloge;
        _estVersionDeTest = estVersionDeTest;
        _dossierProgramme = dossierProgramme;
        _racineDonnees = racineDonnees;
        _attenteEcouteReseau = attenteEcouteReseau is { } delai && delai > TimeSpan.Zero
            ? delai
            : TimeSpan.Zero;
    }

    public ResultatVerificationInstallation Executer(EtatPoste etat)
    {
        ArgumentNullException.ThrowIfNull(etat);
        var points = new List<PointVerification>
        {
            PointService(),
            PointProgramme(),
            PointDonnees(),
            PointReseau(etat.Role),
            PointIcone(),
            PointRole(etat.Role),
        };
        return ResultatVerificationInstallation.Depuis(points, _horloge.GetLocalNow());
    }

    public void Consigner(MagasinVigie magasin, ResultatVerificationInstallation resultat)
    {
        ArgumentNullException.ThrowIfNull(magasin);
        ArgumentNullException.ThrowIfNull(resultat);
        magasin.MettreAJourEtat(etat =>
        {
            etat.VerificationInstallation = new VerificationInstallationEtat
            {
                Ok = resultat.Ok,
                Horodatage = resultat.Horodatage,
                Points = resultat.Points.Select(p => new PointVerificationEtat
                {
                    Cle = p.Cle,
                    Niveau = NomsSchema.De(p.Niveau),
                }).ToList(),
            };
        });
        magasin.Journal.Noter(resultat.Ok
            ? "Verification d'installation : tout est en ordre."
            : MessageEchec(resultat));
    }

    private PointVerification PointService()
    {
        var e = _service.LireEtat();
        var ok = e.Existe && e.LocalSystem && e.DemarrageAutomatiqueNonDiffere && e.RecuperationConfiguree && e.EnMarche;
        return new PointVerification
        {
            Cle = "verif.veille",
            Niveau = ok ? Niveau.EnOrdre : Niveau.Probleme,
        };
    }

    private PointVerification PointProgramme()
    {
        if (!_acl.ProgrammeConforme(_dossierProgramme))
        {
            return new PointVerification { Cle = "verif.protege", Niveau = Niveau.Probleme };
        }

        if (_signature.TousSignes(_dossierProgramme))
        {
            return new PointVerification { Cle = "verif.protege", Niveau = Niveau.EnOrdre };
        }

        return new PointVerification
        {
            Cle = _estVersionDeTest ? "verif.version_test" : "verif.protege",
            Niveau = _estVersionDeTest ? Niveau.Information : Niveau.Probleme,
        };
    }

    private PointVerification PointDonnees()
    {
        var secrets = Path.Combine(_racineDonnees, "secrets");
        var ok = _acl.DonneesConformes(_racineDonnees) && _acl.SecretsConformes(secrets);
        return new PointVerification
        {
            Cle = "verif.protege",
            Niveau = ok ? Niveau.EnOrdre : Niveau.Probleme,
        };
    }

    private PointVerification PointReseau(string role)
    {
        if (role != "serveur")
        {
            var aucuneRegle = !_pareFeu.AReglesPermanentes;
            var pasDEcoute = !_ecoute.TcpEnEcoute(LimitesProtocole.PortTcp)
                && !_ecoute.UdpEnEcoute(LimitesProtocole.PortUdp);
            return new PointVerification
            {
                Cle = "verif.reseau_serveur",
                Niveau = aucuneRegle && pasDEcoute ? Niveau.SansObjet : Niveau.Probleme,
            };
        }

        if (!ReseauServeurEnOrdre() && _attenteEcouteReseau > TimeSpan.Zero)
        {
            AttendreEcouteServeur();
        }

        return new PointVerification
        {
            Cle = "verif.reseau_serveur",
            Niveau = ReseauServeurEnOrdre() ? Niveau.EnOrdre : Niveau.Probleme,
        };
    }

    private bool ReseauServeurEnOrdre() =>
        _pareFeu.AReglesPermanentes
        && _ecoute.TcpEnEcoute(LimitesProtocole.PortTcp)
        && _ecoute.UdpEnEcoute(LimitesProtocole.PortUdp);

    private void AttendreEcouteServeur()
    {
        // Comme verif.icone : le service peut être RUNNING avant d'avoir ouvert
        // TCP 47851 et UDP 47852. On attend sans masquer un vrai échec.
        var limite = _horloge.GetUtcNow() + _attenteEcouteReseau;
        while (_horloge.GetUtcNow() < limite)
        {
            if (ReseauServeurEnOrdre())
            {
                return;
            }

            Thread.Sleep(200);
        }
    }

    internal static string MessageEchec(ResultatVerificationInstallation resultat)
    {
        var cles = resultat.Points
            .Where(p => p.Niveau == Niveau.Probleme)
            .Select(p => p.Cle)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (cles.Length == 0)
        {
            return "Verification d'installation : un point a echoue.";
        }

        return "Verification d'installation : un point a echoue (" + string.Join(", ", cles) + ").";
    }

    private PointVerification PointIcone()
    {
        var ok = _icone.EstInscrite() && _canal.Joignable();
        return new PointVerification
        {
            Cle = "verif.icone",
            Niveau = ok ? Niveau.EnOrdre : Niveau.Probleme,
        };
    }

    private static PointVerification PointRole(string role) => new()
    {
        Cle = "verif.demarrage",
        Niveau = NomsSchema.EstRole(role) ? Niveau.EnOrdre : Niveau.Probleme,
    };
}
