using System.Runtime.InteropServices;
using Vigie.Core.Faits;

namespace Vigie.Service.Faits;

/// <summary>
/// Politique de sortie du pare-feu Windows sur un seul profil
/// (<c>NET_FW_PROFILE_TYPE2</c> 1, 2 ou 4). Jamais un masque combiné.
/// </summary>
public sealed class PareFeuSortieWindows : ISondePareFeuSortie
{
    private readonly ISondeCarteReseau _cartes;
    private readonly ISondeProfilConnexion _profils;

    public PareFeuSortieWindows(ISondeCarteReseau cartes, ISondeProfilConnexion profils)
    {
        _cartes = cartes;
        _profils = profils;
    }

    public LecturePareFeuSortie Lire()
    {
        var profil = ProfilDeLaRouteParDefaut();
        object? policyObj = null;
        try
        {
            var type = Type.GetTypeFromProgID("HNetCfg.FwPolicy2");
            if (type is null)
            {
                return new LecturePareFeuSortie { Echouee = true, Profil = profil };
            }

            policyObj = Activator.CreateInstance(type);
            if (policyObj is null)
            {
                return new LecturePareFeuSortie { Echouee = true, Profil = profil };
            }

            dynamic policy = policyObj;
            if (!AnalyseTeleservices.EstProfilPareFeuUnique(profil))
            {
                profil = AnalyseTeleservices.ProfilDepuisCurrentProfileTypes((int)policy.CurrentProfileTypes);
            }

            if (!AnalyseTeleservices.EstProfilPareFeuUnique(profil))
            {
                return new LecturePareFeuSortie { Echouee = true, Profil = profil };
            }

            var actif = GroupesPareFeuWindows.EstVariantTrue(policy.FirewallEnabled[profil]);
            var action = (int)policy.DefaultOutboundAction[profil];
            return new LecturePareFeuSortie
            {
                PareFeuActif = actif,
                ActionSortie = action,
                Profil = profil,
            };
        }
        catch (Exception)
        {
            return new LecturePareFeuSortie { Echouee = true, Profil = profil };
        }
        finally
        {
            Liberer(policyObj);
        }
    }

    private int ProfilDeLaRouteParDefaut()
    {
        var carte = _cartes.LireRouteParDefaut();
        if (!carte.Trouvee || !carte.Connectee || carte.IfIndex == 0)
        {
            return 0;
        }

        var profil = _profils.Lire(carte.IfIndex);
        if (!profil.Trouve || profil.NetworkCategory is not int categorie)
        {
            return 0;
        }

        return AnalyseReseau.MasquePareFeuDepuisCategorie(categorie);
    }

    private static void Liberer(object? objet)
    {
        if (objet is not null && Marshal.IsComObject(objet))
        {
            try
            {
                Marshal.ReleaseComObject(objet);
            }
            catch (Exception)
            {
            }
        }
    }
}
