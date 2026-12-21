using System.Collections.ObjectModel;
using Vigie.App.Services;
using Vigie.Texts;

namespace Vigie.App.Presentation;

public sealed class PostesCabinetVueModele
{
    public PostesCabinetVueModele(EtatLocalLu etat)
    {
        Titre = Textes.Lire("rubrique.postes");
        ColonnePoste = Textes.Lire("postes.colonne.poste");
        ColonneEtat = Textes.Lire("postes.colonne.etat");
        ColonneSession = Textes.Lire("postes.colonne.session");
        ColonneVu = Textes.Lire("postes.colonne.vu");

        AfficherMessageSeul = EstPosteSeul(etat.Role);
        MessageSeul = AfficherMessageSeul ? Textes.Lire("postes.seul") : "";

        if (!AfficherMessageSeul && etat.ServiceJoignable)
        {
            foreach (var poste in etat.Postes)
            {
                Lignes.Add(new LignePosteVueModele(poste));
            }
        }
    }

    public string Titre { get; }

    public string ColonnePoste { get; }

    public string ColonneEtat { get; }

    public string ColonneSession { get; }

    public string ColonneVu { get; }

    public bool AfficherMessageSeul { get; }

    public string MessageSeul { get; }

    public ObservableCollection<LignePosteVueModele> Lignes { get; } = [];

    public static bool EstPosteSeul(string? role) =>
        role is "posteUnique" or "posteAccesDistant";
}
