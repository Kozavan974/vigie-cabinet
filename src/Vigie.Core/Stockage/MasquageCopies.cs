using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace Vigie.Core.Stockage;

internal static class MasquageCopies
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly UTF8Encoding Utf8Ecriture = new(encoderShouldEmitUTF8Identifier: false);

    public static byte[] Masquer(string nomFichier, ReadOnlySpan<byte> contenu, ReadOnlySpan<byte> cleHmac)
    {
        string texte;
        try
        {
            texte = Utf8.GetString(contenu);
        }
        catch (DecoderFallbackException)
        {
            texte = Encoding.Latin1.GetString(contenu);
        }

        var masque = nomFichier.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)
            ? MasquerXml(texte, cleHmac)
            : MasquerLignes(texte, cleHmac);
        return Utf8Ecriture.GetBytes(masque);
    }

    public static string Empreinte(ReadOnlySpan<byte> cleHmac, string valeur)
    {
        var hash = HMACSHA256.HashData(cleHmac, Utf8.GetBytes(valeur));
        return Convert.ToHexStringLower(hash);
    }

    private static string MasquerLignes(string texte, ReadOnlySpan<byte> cleHmac)
    {
        var lignes = texte.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (var i = 0; i < lignes.Length; i++)
        {
            var ligne = lignes[i];
            var egal = ligne.IndexOf('=');
            if (egal <= 0)
            {
                continue;
            }

            var cle = ligne[..egal].Trim();
            if (!FiltreSecrets.EstCleSensible(cle) && !CleIniSensible(cle))
            {
                continue;
            }

            var valeur = ligne[(egal + 1)..];
            lignes[i] = ligne[..(egal + 1)] + "•••• " + Empreinte(cleHmac, valeur);
        }

        return string.Join("\r\n", lignes);
    }

    private static string MasquerXml(string texte, ReadOnlySpan<byte> cleHmac)
    {
        var cle = cleHmac.ToArray();
        try
        {
            var document = new XmlDocument { XmlResolver = null };
            var reglages = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
            };
            using var lecteur = XmlReader.Create(new StringReader(texte), reglages);
            document.Load(lecteur);
            MasquerNoeud(document.DocumentElement, cle);
            return document.OuterXml;
        }
        catch (Exception)
        {
            return Regex.Replace(
                texte,
                @"<(?<n>[\w:.-]*(password|passwd|pwd|secret|token|login)[\w:.-]*)>(?<v>.*?)</\k<n>>",
                m => "<" + m.Groups["n"].Value + ">•••• " + Empreinte(cle, m.Groups["v"].Value) + "</" + m.Groups["n"].Value + ">",
                RegexOptions.IgnoreCase | RegexOptions.Singleline);
        }
    }

    private static void MasquerNoeud(XmlNode? noeud, ReadOnlySpan<byte> cleHmac)
    {
        if (noeud is null)
        {
            return;
        }

        if (noeud.Attributes is not null)
        {
            foreach (XmlAttribute attribut in noeud.Attributes)
            {
                if (FiltreSecrets.EstCleSensible(attribut.Name) || CleIniSensible(attribut.Name))
                {
                    attribut.Value = "•••• " + Empreinte(cleHmac, attribut.Value);
                }
            }
        }

        if (noeud.ChildNodes.Count == 1 && noeud.FirstChild?.NodeType == XmlNodeType.Text)
        {
            if (FiltreSecrets.EstCleSensible(noeud.LocalName) || CleIniSensible(noeud.LocalName) ||
                noeud.LocalName.Equals("password", StringComparison.OrdinalIgnoreCase) ||
                noeud.LocalName.Equals("login", StringComparison.OrdinalIgnoreCase))
            {
                var valeur = noeud.InnerText;
                noeud.InnerText = "•••• " + Empreinte(cleHmac, valeur);
                return;
            }
        }

        foreach (XmlNode enfant in noeud.ChildNodes)
        {
            MasquerNoeud(enfant, cleHmac);
        }
    }

    private static bool CleIniSensible(string cle) =>
        cle.Contains("password", StringComparison.OrdinalIgnoreCase)
        || cle.Contains("passwd", StringComparison.OrdinalIgnoreCase)
        || cle.Contains("pwd", StringComparison.OrdinalIgnoreCase)
        || cle.Contains("mdp", StringComparison.OrdinalIgnoreCase)
        || cle.Contains("secret", StringComparison.OrdinalIgnoreCase)
        || cle.Contains("token", StringComparison.OrdinalIgnoreCase)
        || cle.Equals("login", StringComparison.OrdinalIgnoreCase);
}
