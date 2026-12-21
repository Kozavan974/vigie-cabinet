using System.Diagnostics.Eventing.Reader;
using System.Xml;
using Vigie.Core.Stockage;

namespace Vigie.Service;

/// <summary>
/// Lit l’événement 27 de Microsoft-Windows-Kernel-Boot. Toute erreur donne
/// <see cref="TypeDemarrage.Inconnu"/> sans faire tomber le service.
/// </summary>
public sealed class LecteurDemarrageWindows : ILecteurDemarrage
{
    public const int TailleMaxXml = 65_536;

    private static readonly string[] Journaux =
    [
        "Microsoft-Windows-Kernel-Boot/Operational",
        "System",
    ];

    private readonly JournalTechnique? _journal;

    public LecteurDemarrageWindows(JournalTechnique? journal = null)
    {
        _journal = journal;
    }

    public TypeDemarrage Lire()
    {
        foreach (var journal in Journaux)
        {
            var type = LireJournal(journal);
            if (type != TypeDemarrage.Inconnu)
            {
                return type;
            }
        }

        _journal?.Noter("Type de demarrage indisponible.");
        return TypeDemarrage.Inconnu;
    }

    public static TypeDemarrage InterpreterXml(string? xml)
    {
        if (string.IsNullOrWhiteSpace(xml) || xml.Length > TailleMaxXml)
        {
            return TypeDemarrage.Inconnu;
        }

        try
        {
            var reglages = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreWhitespace = true,
            };
            using var lecteur = XmlReader.Create(new StringReader(xml), reglages);
            while (lecteur.Read())
            {
                if (lecteur.NodeType != XmlNodeType.Element ||
                    !string.Equals(lecteur.Name, "Data", StringComparison.Ordinal))
                {
                    continue;
                }

                var nom = lecteur.GetAttribute("Name");
                if (!string.Equals(nom, "BootType", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var valeur = lecteur.ReadElementContentAsString();
                return InterpreteValeur(valeur);
            }
        }
        catch (Exception)
        {
            return TypeDemarrage.Inconnu;
        }

        return TypeDemarrage.Inconnu;
    }

    public static TypeDemarrage InterpreteValeur(string? valeur)
    {
        if (!int.TryParse(valeur, out var code))
        {
            return TypeDemarrage.Inconnu;
        }

        return code switch
        {
            0 => TypeDemarrage.Complet,
            1 => TypeDemarrage.Rapide,
            2 => TypeDemarrage.VeilleProlongee,
            _ => TypeDemarrage.Inconnu,
        };
    }

    private TypeDemarrage LireJournal(string nomJournal)
    {
        try
        {
            var requete = new EventLogQuery(nomJournal, PathType.LogName, "*[System[(EventID=27)]]")
            {
                ReverseDirection = true,
                TolerateQueryErrors = true,
            };
            using var lecteur = new EventLogReader(requete);
            using var evenement = lecteur.ReadEvent();
            if (evenement is null)
            {
                return TypeDemarrage.Inconnu;
            }

            return InterpreterXml(evenement.ToXml());
        }
        catch (Exception)
        {
            _journal?.Noter("Lecture du type de demarrage impossible.");
            return TypeDemarrage.Inconnu;
        }
    }
}
