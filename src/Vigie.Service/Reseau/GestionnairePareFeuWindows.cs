using System.Runtime.InteropServices;
using Vigie.Core.Protocole;

namespace Vigie.Service.Reseau;

/// <summary>
/// Règles via COM INetFwPolicy2 (HNetCfg.FwPolicy2), sans PowerShell ni netsh.
/// </summary>
public sealed class GestionnairePareFeuWindows : IGestionnairePareFeu
{
    public bool AReglesPermanentes
    {
        get
        {
            return ReglePresente(LimitesProtocole.NomReglePareFeuTcp)
                && ReglePresente(LimitesProtocole.NomReglePareFeuUdp);
        }
    }

    public bool RegleAppairagePresente
    {
        get
        {
            try
            {
                dynamic policy = CreerPolicy();
                dynamic rules = policy.Rules;
                foreach (dynamic rule in rules)
                {
                    if (string.Equals((string)rule.Name, LimitesProtocole.NomReglePareFeuAppairage, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }
            catch (COMException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }

            return false;
        }
    }

    public void AppliquerReglesPermanentes(IReadOnlyList<string> adressesTailscaleAppairees)
    {
        var adresses = new List<string> { "LocalSubnet" };
        adresses.AddRange(adressesTailscaleAppairees.Where(a => !string.IsNullOrWhiteSpace(a)));
        var remote = string.Join(",", adresses);
        UpsertRegle(LimitesProtocole.NomReglePareFeuTcp, 6, LimitesProtocole.PortTcp.ToString(), remote);
        UpsertRegle(LimitesProtocole.NomReglePareFeuUdp, 17, LimitesProtocole.PortUdp.ToString(), remote);
    }

    public void AppliquerRegleAppairageTailscale(DateTimeOffset fin)
    {
        _ = fin;
        UpsertRegle(
            LimitesProtocole.NomReglePareFeuAppairage,
            6,
            LimitesProtocole.PortTcp.ToString(),
            LimitesProtocole.PlageTailscaleAppairage);
        UpsertRegle(
            LimitesProtocole.NomReglePareFeuAppairage + " UDP",
            17,
            LimitesProtocole.PortUdp.ToString(),
            LimitesProtocole.PlageTailscaleAppairage);
    }

    public void RetirerRegleAppairage()
    {
        SupprimerRegle(LimitesProtocole.NomReglePareFeuAppairage);
        SupprimerRegle(LimitesProtocole.NomReglePareFeuAppairage + " UDP");
    }

    public void RetirerReglesVigie()
    {
        SupprimerRegle(LimitesProtocole.NomReglePareFeuTcp);
        SupprimerRegle(LimitesProtocole.NomReglePareFeuUdp);
        RetirerRegleAppairage();
    }

    private static bool ReglePresente(string nom)
    {
        try
        {
            dynamic policy = CreerPolicy();
            dynamic rules = policy.Rules;
            foreach (dynamic rule in rules)
            {
                if (string.Equals((string)rule.Name, nom, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }
        catch (COMException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        return false;
    }

    private static void UpsertRegle(string nom, int protocole, string portLocal, string remoteAddresses)
    {
        try
        {
            dynamic policy = CreerPolicy();
            dynamic rules = policy.Rules;
            SupprimerRegle(nom);
            var type = Type.GetTypeFromProgID("HNetCfg.FWRule")
                ?? throw new InvalidOperationException("HNetCfg.FWRule indisponible.");
            dynamic rule = Activator.CreateInstance(type)!;
            rule.Name = nom;
            rule.Description = "Vigie";
            rule.Protocol = protocole;
            rule.LocalPorts = portLocal;
            rule.Direction = 1; // IN
            rule.Action = 1; // ALLOW
            rule.Enabled = true;
            rule.Profiles = 2147483647; // ALL
            rule.RemoteAddresses = remoteAddresses;
            rules.Add(rule);
        }
        catch (COMException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static void SupprimerRegle(string nom)
    {
        try
        {
            dynamic policy = CreerPolicy();
            dynamic rules = policy.Rules;
            rules.Remove(nom);
        }
        catch (COMException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (ArgumentException)
        {
        }
    }

    private static dynamic CreerPolicy()
    {
        var type = Type.GetTypeFromProgID("HNetCfg.FwPolicy2")
            ?? throw new InvalidOperationException("HNetCfg.FwPolicy2 indisponible.");
        return Activator.CreateInstance(type)
            ?? throw new InvalidOperationException("Impossible de créer INetFwPolicy2.");
    }
}
