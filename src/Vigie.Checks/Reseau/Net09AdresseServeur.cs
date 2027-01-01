using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Reseau;

public sealed class Net09AdresseServeur : ControleReseau
{
    public Net09AdresseServeur(ISourceFaitsReseau source, TimeProvider? horloge = null)
        : base(source, horloge)
    {
    }

    public override string Code => "NET-09";

    public override Contexte Contexte => Contexte.Service;

    public override RolePoste Roles => RolePoste.PosteCabinet | RolePoste.PosteADistance;

    protected override ResultatControle Evaluer(FaitsReseau faits, DateTimeOffset maintenant)
    {
        var details = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (!string.IsNullOrWhiteSpace(faits.ServerName))
        {
            details["serverName"] = faits.ServerName;
        }

        if (faits.CopieProfilLue)
        {
            details["copie"] = true;
            details["virtualisation"] = faits.VirtualisationActive;
        }

        if (faits.CopieProfilLue && faits.CopieProfilDifferente && faits.VirtualisationActive)
        {
            details["cas"] = "copie";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (faits.ServerNameAbsentOuLocal)
        {
            details["cas"] = "local";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        if (faits.AdresseServeurInconnue)
        {
            details["cas"] = "adresseInconnue";
            return Resultat(Niveau.NonVerifie, maintenant, details);
        }

        if (faits.AdresseDifferente)
        {
            details["cas"] = "ancienne";
            return Resultat(Niveau.Probleme, maintenant, details);
        }

        details["cas"] = "ok";
        return Resultat(Niveau.EnOrdre, maintenant, details);
    }
}
