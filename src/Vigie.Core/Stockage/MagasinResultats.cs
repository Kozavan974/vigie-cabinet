using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Vigie.Core.Stockage;

internal sealed class MagasinResultats
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);
    private readonly CheminsStockage _chemins;
    private readonly LimitesStockage _limites;
    private readonly JournalTechnique _journal;
    private readonly TimeProvider _horloge;

    public MagasinResultats(
        CheminsStockage chemins,
        LimitesStockage limites,
        JournalTechnique journal,
        TimeProvider horloge)
    {
        _chemins = chemins;
        _limites = limites;
        _journal = journal;
        _horloge = horloge;
    }

    public ResultatStocke Enregistrer(ResultatStocke resultat)
    {
        ArgumentNullException.ThrowIfNull(resultat);
        if (!resultat.EstValide())
        {
            return ResultatStocke.NonVerifie(
                string.IsNullOrWhiteSpace(resultat.Code) ? "INCONNU" : resultat.Code,
                string.IsNullOrWhiteSpace(resultat.NomPoste) ? "poste" : resultat.NomPoste,
                resultat.Contexte,
                _horloge.GetLocalNow());
        }

        var dossier = _chemins.ResultatsDuPoste(resultat.NomPoste);
        Directory.CreateDirectory(dossier);
        var derniers = LireDerniers(resultat.NomPoste).ToList();
        var precedent = derniers.FirstOrDefault(r => r.Code == resultat.Code);
        derniers.RemoveAll(r => r.Code == resultat.Code);
        derniers.Add(resultat);

        var jsonDernier = JsonSerializer.Serialize(derniers, OptionsJson.Indentees);
        var octets = Utf8.GetBytes(jsonDernier);
        if (octets.Length > _limites.TailleMaxResultat)
        {
            _journal.Noter("Ecriture de resultat refusee : trop grand.");
            return ResultatStocke.NonVerifie(resultat.Code, resultat.NomPoste, resultat.Contexte, _horloge.GetLocalNow());
        }

        if (!EcritureSure.EcrireAtomique(Path.Combine(dossier, "dernier.json"), octets, _journal))
        {
            return ResultatStocke.NonVerifie(resultat.Code, resultat.NomPoste, resultat.Contexte, _horloge.GetLocalNow());
        }

        if (precedent is null || precedent.Niveau != resultat.Niveau)
        {
            AjouterLigneDatee(dossier, resultat);
        }

        return resultat;
    }

    public IReadOnlyList<ResultatStocke> LireDerniers(string nomPoste)
    {
        var chemin = Path.Combine(_chemins.ResultatsDuPoste(nomPoste), "dernier.json");
        if (!File.Exists(chemin))
        {
            return [];
        }

        var texte = EcritureSure.LireTexte(chemin, _limites.TailleMaxResultat, out var tropGrand);
        if (tropGrand || texte is null)
        {
            EcritureSure.MettreDeCote(chemin, _journal);
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(texte);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                EcritureSure.MettreDeCote(chemin, _journal);
                return [];
            }

            var liste = JsonSerializer.Deserialize<List<ResultatStocke>>(texte, OptionsJson.Indentees);
            if (liste is null)
            {
                EcritureSure.MettreDeCote(chemin, _journal);
                return [];
            }

            foreach (var item in liste)
            {
                if (!item.EstValide())
                {
                    item.Niveau = Niveau.NonVerifie;
                }
            }

            return liste;
        }
        catch (Exception)
        {
            EcritureSure.MettreDeCote(chemin, _journal);
            return [];
        }
    }

    public ResultatStocke LireDernier(string nomPoste, string code)
    {
        var trouve = LireDerniers(nomPoste).FirstOrDefault(r => r.Code == code);
        return trouve ?? ResultatStocke.NonVerifie(code, nomPoste, Contexte.Service, _horloge.GetLocalNow());
    }

    public IEnumerable<string> FichiersDates()
    {
        if (!Directory.Exists(_chemins.Resultats))
        {
            yield break;
        }

        foreach (var dossier in Directory.GetDirectories(_chemins.Resultats))
        {
            foreach (var fichier in Directory.GetFiles(dossier, "*.jsonl"))
            {
                yield return fichier;
            }
        }
    }

    public void NeGarderQueDerniers()
    {
        foreach (var fichier in FichiersDates().ToList())
        {
            try
            {
                File.Delete(fichier);
            }
            catch (Exception)
            {
                _journal.Noter("Effacement d'un resultat date impossible.");
            }
        }
    }

    private void AjouterLigneDatee(string dossier, ResultatStocke resultat)
    {
        var jour = resultat.MesureLe.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var fichier = Path.Combine(dossier, jour + ".jsonl");
        var ligne = JsonSerializer.Serialize(resultat, OptionsJson.Compactes);
        var octets = Utf8.GetBytes(ligne + "\n");
        try
        {
            if (File.Exists(fichier) && new FileInfo(fichier).Length + octets.Length > _limites.TailleMaxResultat)
            {
                _journal.Noter("Ajout de resultat date refuse : trop grand.");
                return;
            }

            using var flux = new FileStream(
                fichier,
                FileMode.Append,
                FileAccess.Write,
                FileShare.ReadWrite | FileShare.Delete);
            flux.Write(octets);
            flux.Flush(flushToDisk: true);
        }
        catch (Exception)
        {
            _journal.Noter("Ajout de resultat date impossible.");
        }
    }
}
