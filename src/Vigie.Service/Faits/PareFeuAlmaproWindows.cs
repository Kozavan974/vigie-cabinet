using System.Runtime.InteropServices;
using Vigie.Core.Faits;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.System.SecurityCenter;

namespace Vigie.Service.Faits;

/// <summary>
/// Pare-feu Windows (INetFwPolicy2) et pare-feu tiers (IWSCProductList).
/// L’échec WSC (Windows Server) est ignoré.
/// </summary>
public sealed class PareFeuAlmaproWindows : ISondePareFeuAlmaPro
{
    public LecturePareFeuAlmaPro Lire()
    {
        var reseau = ReseauActifWindows.Lire();
        var profil = ProfilDepuisAdaptateur(reseau.Adaptateur);
        var lecture = new LecturePareFeuAlmaPro
        {
            AdresseLocale = reseau.AdresseLocale,
            PrefixeSousReseau = reseau.Prefixe,
            ProfilActif = profil,
            PareFeuTiersActif = PareFeuTiersActif(),
        };

        object? policyObj = null;
        try
        {
            var type = Type.GetTypeFromProgID("HNetCfg.FwPolicy2");
            if (type is null)
            {
                return new LecturePareFeuAlmaPro { Echouee = true, PareFeuTiersActif = lecture.PareFeuTiersActif };
            }

            policyObj = Activator.CreateInstance(type);
            if (policyObj is null)
            {
                return new LecturePareFeuAlmaPro { Echouee = true, PareFeuTiersActif = lecture.PareFeuTiersActif };
            }

            dynamic policy = policyObj;
            if (profil == 0)
            {
                profil = PremierProfil((int)policy.CurrentProfileTypes);
                lecture = new LecturePareFeuAlmaPro
                {
                    AdresseLocale = lecture.AdresseLocale,
                    PrefixeSousReseau = lecture.PrefixeSousReseau,
                    ProfilActif = profil,
                    PareFeuTiersActif = lecture.PareFeuTiersActif,
                };
            }

            var actif = true;
            try
            {
                actif = (bool)policy.FirewallEnabled[profil == 0 ? 2 : profil];
            }
            catch (Exception)
            {
                actif = true;
            }

            var regles = new List<ReglePareFeuFaits>();
            foreach (dynamic rule in policy.Rules)
            {
                try
                {
                    regles.Add(new ReglePareFeuFaits
                    {
                        Nom = (string?)rule.Name,
                        Active = (bool)rule.Enabled,
                        Direction = (int)rule.Direction,
                        Action = (int)rule.Action,
                        Protocole = (int)rule.Protocol,
                        PortsLocaux = (string?)rule.LocalPorts,
                        AdressesDistantes = (string?)rule.RemoteAddresses,
                        Programme = (string?)rule.ApplicationName,
                        Profils = (int)rule.Profiles,
                    });
                }
                catch (Exception)
                {
                }
                finally
                {
                    Liberer(rule);
                }
            }

            return new LecturePareFeuAlmaPro
            {
                PareFeuTiersActif = lecture.PareFeuTiersActif,
                PareFeuWindowsActif = actif,
                ProfilActif = lecture.ProfilActif,
                AdresseLocale = lecture.AdresseLocale,
                PrefixeSousReseau = lecture.PrefixeSousReseau,
                Regles = regles,
            };
        }
        catch (Exception)
        {
            return new LecturePareFeuAlmaPro
            {
                Echouee = true,
                PareFeuTiersActif = lecture.PareFeuTiersActif,
                AdresseLocale = lecture.AdresseLocale,
                PrefixeSousReseau = lecture.PrefixeSousReseau,
                ProfilActif = lecture.ProfilActif,
            };
        }
        finally
        {
            Liberer(policyObj);
        }
    }

    private static bool PareFeuTiersActif()
    {
        object? listeObj = null;
        try
        {
            var type = Type.GetTypeFromCLSID(new Guid("17072F7B-9ABE-4A74-A261-1EB76B55107A"));
            if (type is null)
            {
                return false;
            }

            listeObj = Activator.CreateInstance(type);
            if (listeObj is null)
            {
                return false;
            }

            dynamic liste = listeObj;
            liste.Initialize(1); // WSC_SECURITY_PROVIDER_FIREWALL
            int n = liste.Count;
            for (var i = 0; i < n; i++)
            {
                object? produitObj = null;
                try
                {
                    produitObj = liste.Item[i];
                    if (produitObj is null)
                    {
                        continue;
                    }

                    dynamic produit = produitObj;
                    var nom = (string?)produit.ProductName;
                    var etat = (int)produit.ProductState;
                    if (etat == 0 && !AnalyseAlmaPro.EstPareFeuWindows(nom))
                    {
                        return true;
                    }
                }
                catch (Exception)
                {
                }
                finally
                {
                    Liberer(produitObj);
                }
            }
        }
        catch (Exception)
        {
            // Centre de sécurité absent (Windows Server) : ignorer.
        }
        finally
        {
            Liberer(listeObj);
        }

        return false;
    }

    private static int ProfilDepuisAdaptateur(Guid adaptateur)
    {
        if (adaptateur == Guid.Empty)
        {
            return 0;
        }

        object? nlmObj = null;
        try
        {
            var type = Type.GetTypeFromProgID("NetworkListManager");
            if (type is null)
            {
                return 0;
            }

            nlmObj = Activator.CreateInstance(type);
            if (nlmObj is null)
            {
                return 0;
            }

            dynamic nlm = nlmObj;
            foreach (dynamic connexion in nlm.GetNetworkConnections())
            {
                try
                {
                    Guid id = connexion.GetAdapterId();
                    if (id != adaptateur)
                    {
                        continue;
                    }

                    dynamic reseau = connexion.GetNetwork();
                    try
                    {
                        var categorie = (int)reseau.GetCategory();
                        return categorie switch
                        {
                            0 => 4, // PUBLIC
                            1 => 2, // PRIVATE
                            2 => 1, // DOMAIN
                            _ => 0,
                        };
                    }
                    finally
                    {
                        Liberer(reseau);
                    }
                }
                catch (Exception)
                {
                }
                finally
                {
                    Liberer(connexion);
                }
            }
        }
        catch (Exception)
        {
        }
        finally
        {
            Liberer(nlmObj);
        }

        return 0;
    }

    private static int PremierProfil(int masque)
    {
        if ((masque & 1) != 0)
        {
            return 1;
        }

        if ((masque & 2) != 0)
        {
            return 2;
        }

        if ((masque & 4) != 0)
        {
            return 4;
        }

        return 2;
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
