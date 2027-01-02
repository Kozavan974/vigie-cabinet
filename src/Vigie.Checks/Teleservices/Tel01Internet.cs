using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Teleservices;

public sealed class Tel01Internet : ControleTeleservices
{
    public Tel01Internet(ISourceFaitsTeleservices source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "TEL-01";

    protected override ResultatControle Evaluer(FaitsTeleservices faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (!faits.TestsInternet)
        {
            details["cas"] = "desactive";
            return Resultat(Niveau.SansObjet, maintenant, details);
        }

        if (faits.CarteAbsente)
        {
            details["cas"] = "carte";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        details["essais"] = faits.EssaisPing;
        details["profil"] = faits.ProfilPareFeu;
        details["parefeu"] = faits.PareFeuActif;
        if (faits.PingOk)
        {
            details["cas"] = "ok";
            return Resultat(Niveau.EnOrdre, maintenant, details);
        }

        if (faits.SortieBloquee)
        {
            details["cas"] = "parefeu";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (faits.ServeurJoignable)
        {
            details["cas"] = "box";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["cas"] = "coupe";
        return Resultat(Niveau.Probleme, maintenant, details);
    }
}
