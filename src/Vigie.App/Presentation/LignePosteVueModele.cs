using System.Globalization;
using Vigie.App.Services;
using Vigie.Texts;

namespace Vigie.App.Presentation;

public sealed class LignePosteVueModele
{
    public LignePosteVueModele(PosteLu poste)
    {
        var distant = poste.Role == "posteADistance";
        NomPoste = distant
            ? poste.NomPoste + " — " + Textes.Lire("postes.mention.distance")
            : poste.NomPoste;
        var (libelle, categorie) = CorrespondanceEtatPresence.Pour(poste.Etat);
        LibelleEtat = libelle;
        Categorie = categorie;
        SessionOuverte = Textes.Lire(poste.SessionOuverte ? "postes.session.oui" : "postes.session.non");
        CeQueVigieAVu = FormaterVu(poste.DernierContact);
        PeutReveiller = !distant && categorie is CategorieVisuelle.Veille or CategorieVisuelle.Eteint;
        LibelleReveiller = Textes.Lire(distant ? "bouton.distant_allumer_sur_place" : "bouton.reveiller_ce_poste");
    }

    public string NomPoste { get; }

    public string LibelleEtat { get; }

    public CategorieVisuelle Categorie { get; }

    public string SessionOuverte { get; }

    public string CeQueVigieAVu { get; }

    public bool PeutReveiller { get; }

    public string LibelleReveiller { get; }

    private static string FormaterVu(string? dernierContact)
    {
        if (string.IsNullOrWhiteSpace(dernierContact))
        {
            return Textes.Lire("postes.vu.inconnu");
        }

        if (DateTimeOffset.TryParse(dernierContact, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var instant))
        {
            return instant.ToLocalTime().ToString("g", CultureInfo.GetCultureInfo("fr-FR"));
        }

        return Textes.Lire("postes.vu.inconnu");
    }
}
