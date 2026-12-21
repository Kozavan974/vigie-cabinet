using Vigie.Core.Protocole;
using Vigie.Core.Stockage;

namespace Vigie.Service.Reseau;

/// <summary>
/// Fenêtre d'appairage persistée dans etat.json (fin + essais).
/// </summary>
public sealed class FenetreAppairageService
{
    private readonly MagasinVigie _magasin;
    private readonly IGestionnairePareFeu _pareFeu;
    private readonly TimeProvider _horloge;

    public FenetreAppairageService(MagasinVigie magasin, IGestionnairePareFeu pareFeu, TimeProvider? horloge = null)
    {
        _magasin = magasin;
        _pareFeu = pareFeu;
        _horloge = horloge ?? TimeProvider.System;
    }

    public bool EstOuverte
    {
        get
        {
            var f = _magasin.Etat.FenetreAppairage;
            if (!f.Ouverte || f.Fin is null)
            {
                return false;
            }

            if (_horloge.GetUtcNow() >= f.Fin.Value)
            {
                Fermer();
                return false;
            }

            return true;
        }
    }

    public void Ouvrir(TimeSpan duree)
    {
        var fin = _horloge.GetUtcNow().Add(duree);
        var etat = _magasin.Etat;
        etat.FenetreAppairage.Ouverte = true;
        etat.FenetreAppairage.Fin = fin;
        etat.FenetreAppairage.Essais = 0;
        _magasin.EcrireEtat(etat);
        _pareFeu.AppliquerRegleAppairageTailscale(fin);
    }

    public void OuvrirInstallation() => Ouvrir(LimitesProtocole.FenetreAppairageInstallation);

    public void OuvrirAjoutPoste() => Ouvrir(LimitesProtocole.FenetreAppairageAjout);

    public void Fermer()
    {
        var etat = _magasin.Etat;
        etat.FenetreAppairage.Ouverte = false;
        etat.FenetreAppairage.Fin = null;
        _magasin.EcrireEtat(etat);
        _pareFeu.RetirerRegleAppairage();
    }

    public bool CompterEssaiEtPeutContinuer()
    {
        if (!EstOuverte)
        {
            return false;
        }

        var etat = _magasin.Etat;
        etat.FenetreAppairage.Essais++;
        var ok = etat.FenetreAppairage.Essais < LimitesProtocole.EssaisAppairageMax;
        if (!ok)
        {
            etat.FenetreAppairage.Ouverte = false;
            etat.FenetreAppairage.Fin = null;
            _magasin.EcrireEtat(etat);
            _pareFeu.RetirerRegleAppairage();
            return false;
        }

        _magasin.EcrireEtat(etat);
        return true;
    }

    public void RestaurerApresDemarrage()
    {
        _pareFeu.RetirerRegleAppairage();
        var f = _magasin.Etat.FenetreAppairage;
        if (!f.Ouverte || f.Fin is null || _horloge.GetUtcNow() >= f.Fin.Value)
        {
            if (f.Ouverte)
            {
                Fermer();
            }

            return;
        }

        _pareFeu.AppliquerRegleAppairageTailscale(f.Fin.Value);
    }
}
