using System.Runtime.InteropServices;
using Vigie.Core.Faits;

namespace Vigie.Service.Faits;

/// <summary>
/// Groupes de règles du pare-feu, identifiants indépendants de la langue.
/// Seul VARIANT_TRUE (−1) compte comme groupe activé.
/// </summary>
public sealed class GroupesPareFeuWindows : ISondeGroupesPareFeu
{
    public LectureGroupesPareFeu Lire(int masqueProfil)
    {
        if (masqueProfil is not (1 or 2 or 4))
        {
            return new LectureGroupesPareFeu { Echouee = true };
        }

        object? policyObj = null;
        try
        {
            var type = Type.GetTypeFromProgID("HNetCfg.FwPolicy2");
            if (type is null)
            {
                return new LectureGroupesPareFeu { Echouee = true };
            }

            policyObj = Activator.CreateInstance(type);
            if (policyObj is null)
            {
                return new LectureGroupesPareFeu { Echouee = true };
            }

            dynamic policy = policyObj;
            return new LectureGroupesPareFeu
            {
                DecouverteActive = GroupeActif(policy, masqueProfil, AnalyseReseau.GroupeDecouverte),
                PartageActif = GroupeActif(policy, masqueProfil, AnalyseReseau.GroupePartageFichiers),
            };
        }
        catch (Exception)
        {
            return new LectureGroupesPareFeu { Echouee = true };
        }
        finally
        {
            Liberer(policyObj);
        }
    }

    private static bool GroupeActif(dynamic policy, int masque, string groupe)
    {
        object? brut = policy.IsRuleGroupEnabled(masque, groupe);
        return EstVariantTrue(brut);
    }

    internal static bool EstVariantTrue(object? valeur) => valeur switch
    {
        bool b => b,
        short s => s == -1,
        int i => i == -1,
        _ => false,
    };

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
