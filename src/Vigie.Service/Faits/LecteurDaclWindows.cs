using System.Runtime.InteropServices;
using Vigie.Core.Faits;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security;
using Windows.Win32.Security.Authorization;

namespace Vigie.Service.Faits;

/// <summary>
/// Lecture d’une DACL : ACE Allow/Deny, SID, masque, InheritOnly.
/// DACL nulle = tout autoriser ; DACL absente = droits non confirmés.
/// </summary>
internal static class LecteurDaclWindows
{
    private const byte AccessAllowedAceType = 0;
    private const byte AccessDeniedAceType = 1;
    private const byte InheritOnlyAce = 0x08;

    public static DroitsDossierFaits DepuisDescripteur(nint descripteur, uint masqueRequis)
    {
        if (descripteur == 0)
        {
            return new DroitsDossierFaits { DescripteurLu = false };
        }

        unsafe
        {
            var sd = new PSECURITY_DESCRIPTOR((void*)descripteur);
            if (!PInvoke.IsValidSecurityDescriptor(sd))
            {
                return new DroitsDossierFaits { DescripteurLu = false };
            }

            BOOL presente = false;
            ACL* dacl = null;
            BOOL defaulted = false;
            if (!PInvoke.GetSecurityDescriptorDacl(sd, &presente, &dacl, &defaulted))
            {
                return new DroitsDossierFaits { DescripteurLu = false };
            }

            if (!presente)
            {
                return new DroitsDossierFaits { DescripteurLu = false };
            }

            if (dacl is null)
            {
                return new DroitsDossierFaits { DescripteurLu = true, DaclNulle = true };
            }

            var aces = LireAces(dacl);
            AnalyseAlmaPro.EvaluerDacl(
                aces,
                masqueRequis,
                out var allowEveryone,
                out var allowUsers,
                out var denyEveryone,
                out var denyUsers);
            return new DroitsDossierFaits
            {
                DescripteurLu = true,
                AutoriseToutLeMonde = allowEveryone,
                AutoriseUtilisateurs = allowUsers,
                RefuseToutLeMonde = denyEveryone,
                RefuseUtilisateurs = denyUsers,
            };
        }
    }

    public static unsafe DroitsDossierFaits DepuisNom(string nom, SE_OBJECT_TYPE type, uint masqueRequis)
    {
        PSECURITY_DESCRIPTOR sd = default;
        try
        {
            {
                var statut = PInvoke.GetNamedSecurityInfo(
                    nom,
                    type,
                    OBJECT_SECURITY_INFORMATION.DACL_SECURITY_INFORMATION,
                    out _,
                    out _,
                    out _,
                    out _,
                    out sd);
                if (statut != 0 || sd.Value is null)
                {
                    return new DroitsDossierFaits { DescripteurLu = false };
                }

                return DepuisDescripteur((nint)sd.Value, masqueRequis);
            }
        }
        catch (Exception)
        {
            return new DroitsDossierFaits { DescripteurLu = false };
        }
        finally
        {
            if (sd.Value is not null)
            {
                PInvoke.LocalFree(new HLOCAL((nint)sd.Value));
            }
        }
    }

    private static unsafe List<AceFaits> LireAces(ACL* dacl)
    {
        var liste = new List<AceFaits>();
        var n = dacl->AceCount;
        for (uint i = 0; i < n; i++)
        {
            void* acePtr = null;
            if (!PInvoke.GetAce(dacl, i, &acePtr) || acePtr is null)
            {
                continue;
            }

            var header = (ACE_HEADER*)acePtr;
            var inheritOnly = (header->AceFlags & InheritOnlyAce) != 0;
            var refuse = header->AceType == AccessDeniedAceType;
            if (header->AceType != AccessAllowedAceType && header->AceType != AccessDeniedAceType)
            {
                continue;
            }

            uint masque;
            nint sid;
            if (refuse)
            {
                var ace = (ACCESS_DENIED_ACE*)acePtr;
                masque = ace->Mask;
                sid = (nint)(&ace->SidStart);
            }
            else
            {
                var ace = (ACCESS_ALLOWED_ACE*)acePtr;
                masque = ace->Mask;
                sid = (nint)(&ace->SidStart);
            }

            var sidTexte = SidVersTexte(sid);
            if (sidTexte is null)
            {
                continue;
            }

            liste.Add(new AceFaits
            {
                Sid = sidTexte,
                Masque = masque,
                Refuse = refuse,
                InheritOnly = inheritOnly,
            });
        }

        return liste;
    }

    private static unsafe string? SidVersTexte(nint sid)
    {
        PWSTR texte = default;
        try
        {
            if (!PInvoke.ConvertSidToStringSid(new PSID((void*)sid), out texte) || texte.Value is null)
            {
                return null;
            }

            return texte.ToString();
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            if (texte.Value is not null)
            {
                PInvoke.LocalFree(new HLOCAL((nint)texte.Value));
            }
        }
    }
}
