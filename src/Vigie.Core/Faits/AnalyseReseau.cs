using System.Net;
using Vigie.Core.Almapro;

namespace Vigie.Core.Faits;

/// <summary>
/// Règles pures du groupe Réseau : profils, SERVERNAME local, Tailscale.
/// </summary>
public static class AnalyseReseau
{
    public const int CategoriePublique = 0;
    public const int CategoriePrivee = 1;
    public const int CategorieDomaine = 2;

    public const int PareFeuDomaine = 1;
    public const int PareFeuPrive = 2;
    public const int PareFeuPublic = 4;

    public const int PortSmb = 445;
    public const string GroupeDecouverte = "@FirewallAPI.dll,-32752";
    public const string GroupePartageFichiers = "@FirewallAPI.dll,-28502";
    public const string CodeReseauIntrouvable = "0x80070035";

    public static readonly TimeSpan DelaiDns = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan DelaiTcp = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan FenetreNet06 = TimeSpan.FromSeconds(90);

    /// <summary>
    /// Convertit <c>MSFT_NetConnectionProfile.NetworkCategory</c>
    /// (0 Public, 1 Privé, 2 Domaine) vers le masque
    /// <c>NET_FW_PROFILE_TYPE2</c> (4 Public, 2 Privé, 1 Domaine).
    /// </summary>
    public static int MasquePareFeuDepuisCategorie(int networkCategory) => networkCategory switch
    {
        CategoriePublique => PareFeuPublic,
        CategoriePrivee => PareFeuPrive,
        CategorieDomaine => PareFeuDomaine,
        _ => 0,
    };

    public static bool CategorieConnue(int networkCategory) =>
        networkCategory is CategoriePublique or CategoriePrivee or CategorieDomaine;

    public static bool EstNomLocal(string? nom, string nomMachine)
    {
        if (string.IsNullOrWhiteSpace(nom))
        {
            return true;
        }

        var texte = nom.Trim();
        if (texte.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || texte.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
            || texte.Equals("::1", StringComparison.OrdinalIgnoreCase)
            || texte == ".")
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(nomMachine)
            && texte.Equals(nomMachine, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return IPAddress.TryParse(texte, out var ip) && IPAddress.IsLoopback(ip);
    }

    public static bool AdressesSeRecoupent(
        IReadOnlyList<IPAddress> gauche,
        IReadOnlyList<IPAddress> droite)
    {
        foreach (var a in gauche)
        {
            foreach (var b in droite)
            {
                if (a.Equals(b))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public static IReadOnlyList<IPAddress> ResoudreOuIp(string? nom, IResolveurNom resolveur)
    {
        if (string.IsNullOrWhiteSpace(nom))
        {
            return [];
        }

        var texte = nom.Trim();
        if (IPAddress.TryParse(texte, out var ip))
        {
            return [ip];
        }

        return resolveur.Resoudre(texte, DelaiDns);
    }
}
