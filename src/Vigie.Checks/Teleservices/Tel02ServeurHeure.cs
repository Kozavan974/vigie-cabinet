using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Teleservices;

public sealed class Tel02ServeurHeure : ControleTeleservices
{
    public Tel02ServeurHeure(ISourceFaitsTeleservices source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "TEL-02";

    protected override ResultatControle Evaluer(FaitsTeleservices faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (!faits.TestsInternet)
        {
            details["cas"] = "desactive";
            return Resultat(Niveau.SansObjet, maintenant, details);
        }

        if (string.IsNullOrWhiteSpace(faits.RegionFuseau))
        {
            details["cas"] = "fuseau";
            return Resultat(Niveau.SansObjet, maintenant, details);
        }

        details["region"] = faits.RegionFuseau;
        if (!faits.ConfigXmlLue)
        {
            details["cas"] = "config";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (faits.PortHeureInvalide)
        {
            details["cas"] = "port";
            details["port"] = faits.NtpPortTexte;
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["port"] = faits.NtpPort;
        if (!string.IsNullOrWhiteSpace(faits.ServeurHeureConseille))
        {
            details["conseil"] = faits.ServeurHeureConseille;
        }

        if (string.IsNullOrWhiteSpace(faits.NtpServer))
        {
            var dernier = faits.DernierServeurHeureNtp;
            if (faits.VersionAlmaproChangee && !string.IsNullOrWhiteSpace(dernier))
            {
                details["cas"] = "efface";
                details["ancien"] = dernier;
                return Resultat(Niveau.ASurveiller, maintenant, details);
            }

            details["cas"] = "vide";
            return Resultat(Niveau.ASurveiller, maintenant, details);
        }

        details["serveur"] = faits.NtpServer;
        if (faits.SntpOk)
        {
            details["cas"] = "ok";
            return Resultat(Niveau.EnOrdre, maintenant, details);
        }

        details["cas"] = "muet";
        return Resultat(Niveau.Probleme, maintenant, details);
    }
}
