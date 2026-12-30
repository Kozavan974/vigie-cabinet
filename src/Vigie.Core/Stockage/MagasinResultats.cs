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
    private readonly Func<string> _lireFuseau;
    private readonly object _verrou = new();

    public MagasinResultats(
        CheminsStockage chemins,
        LimitesStockage limites,
        JournalTechnique journal,
        TimeProvider horloge,
        Func<string>? lireFuseau = null)
    {
        _chemins = chemins;
        _limites = limites;
        _journal = journal;
        _horloge = horloge;
        _lireFuseau = lireFuseau ?? (() => horloge.LocalTimeZone.Id);
    }

    public ResultatStocke Enregistrer(ResultatStocke resultat)
    {
        ArgumentNullException.ThrowIfNull(resultat);
        lock (_verrou)
        {
            return EnregistrerSansVerrou(resultat);
        }
    }

    public IReadOnlyList<ResultatStocke> EnregistrerLot(IReadOnlyList<ResultatStocke> resultats)
    {
        ArgumentNullException.ThrowIfNull(resultats);
        var rendus = new List<ResultatStocke>(resultats.Count);
        lock (_verrou)
        {
            foreach (var resultat in resultats)
            {
                rendus.Add(EnregistrerSansVerrou(resultat));
            }
        }

        return rendus;
    }

    public IReadOnlyList<ResultatStocke> LireDerniers(string nomPoste)
    {
        lock (_verrou)
        {
            return LireDerniersSansVerrou(nomPoste);
        }
    }

    public ResultatStocke LireDernier(string nomPoste, string code)
    {
        var trouve = LireDerniers(nomPoste).FirstOrDefault(r => r.Code == code);
        return trouve ?? ResultatStocke.NonVerifie(code, nomPoste ?? "", Contexte.Service, MaintenantCabinet());
    }

    public IReadOnlyList<ResultatStocke> LireLignesDatees(string nomPoste, string jour)
    {
        lock (_verrou)
        {
            if (!CheminsStockage.NomDossierResultatValide(nomPoste) ||
                string.IsNullOrWhiteSpace(jour) ||
                jour.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return [];
            }

            var fichier = Path.Combine(_chemins.ResultatsDuPoste(nomPoste), jour + ".jsonl");
            return LireJsonl(fichier);
        }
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

    private ResultatStocke EnregistrerSansVerrou(ResultatStocke resultat)
    {
        if (!resultat.EstValide() || !CheminsStockage.NomDossierResultatValide(resultat.NomPoste))
        {
            _journal.Noter("Ecriture de resultat refusee : nom de poste invalide.");
            return ResultatStocke.NonVerifie(
                string.IsNullOrWhiteSpace(resultat.Code) ? "INCONNU" : resultat.Code,
                "poste",
                resultat.Contexte,
                MaintenantCabinet());
        }

        resultat = Normaliser(resultat);
        var dossier = _chemins.ResultatsDuPoste(resultat.NomPoste);
        Directory.CreateDirectory(dossier);
        var derniers = LireDerniersSansVerrou(resultat.NomPoste).ToList();
        var precedent = derniers.FirstOrDefault(r => r.Code == resultat.Code);
        derniers.RemoveAll(r => r.Code == resultat.Code);
        derniers.Add(resultat);

        var jsonDernier = JsonSerializer.Serialize(derniers, OptionsJson.Indentees);
        var octets = Utf8.GetBytes(jsonDernier);
        if (octets.Length > _limites.TailleMaxResultat)
        {
            _journal.Noter("Ecriture de resultat refusee : trop grand.");
            return ResultatStocke.NonVerifie(resultat.Code, resultat.NomPoste, resultat.Contexte, MaintenantCabinet());
        }

        if (!EcritureSure.EcrireAtomique(Path.Combine(dossier, "dernier.json"), octets, _journal))
        {
            return ResultatStocke.NonVerifie(resultat.Code, resultat.NomPoste, resultat.Contexte, MaintenantCabinet());
        }

        if (precedent is null || precedent.Niveau != resultat.Niveau)
        {
            AjouterLigneDatee(dossier, resultat);
        }

        return resultat;
    }

    private IReadOnlyList<ResultatStocke> LireDerniersSansVerrou(string nomPoste)
    {
        if (!CheminsStockage.NomDossierResultatValide(nomPoste))
        {
            return [];
        }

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

    private IReadOnlyList<ResultatStocke> LireJsonl(string fichier)
    {
        var resultat = new List<ResultatStocke>();
        if (!File.Exists(fichier))
        {
            return resultat;
        }

        var info = new FileInfo(fichier);
        if (info.Length > _limites.TailleMaxResultat)
        {
            EcritureSure.MettreDeCote(fichier, _journal);
            return resultat;
        }

        string texte;
        try
        {
            using var flux = new FileStream(
                fichier,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            using var lecteur = new StreamReader(flux, Utf8, detectEncodingFromByteOrderMarks: true);
            texte = lecteur.ReadToEnd();
        }
        catch (Exception)
        {
            _journal.Noter("Lecture d'un resultat date impossible.");
            return resultat;
        }

        var termineParFinDeLigne = texte.EndsWith('\n');
        var brutes = texte.Split('\n');
        for (var i = 0; i < brutes.Length; i++)
        {
            var brute = brutes[i].TrimEnd('\r');
            if (brute.Length == 0)
            {
                continue;
            }

            var derniere = i == brutes.Length - 1;
            try
            {
                var ligne = JsonSerializer.Deserialize<ResultatStocke>(brute, OptionsJson.Compactes);
                if (ligne is null || !ligne.EstValide())
                {
                    throw new JsonException("Ligne hors schema.");
                }

                resultat.Add(ligne);
            }
            catch (Exception)
            {
                if (derniere && !termineParFinDeLigne)
                {
                    continue;
                }

                _journal.Noter("Ligne de resultat illisible ignoree.");
            }
        }

        return resultat;
    }

    private void AjouterLigneDatee(string dossier, ResultatStocke resultat)
    {
        var local = FuseauCabinet.Convertir(resultat.MesureLe, _lireFuseau(), _horloge);
        var jour = local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var fichier = Path.Combine(dossier, jour + ".jsonl");
        var ligne = JsonSerializer.Serialize(resultat, OptionsJson.Compactes);
        var octets = Utf8.GetBytes(ligne + "\n");
        try
        {
            if (File.Exists(fichier))
            {
                var taille = new FileInfo(fichier).Length;
                if (taille > _limites.TailleMaxResultat)
                {
                    EcritureSure.MettreDeCote(fichier, _journal);
                    return;
                }

                if (taille + octets.Length > _limites.TailleMaxResultat)
                {
                    _journal.Noter("Ajout de resultat date refuse : trop grand.");
                    return;
                }
            }
            else if (octets.Length > _limites.TailleMaxResultat)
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

    private ResultatStocke Normaliser(ResultatStocke resultat)
    {
        resultat.MesureLe = FuseauCabinet.Convertir(
            resultat.MesureLe == default ? _horloge.GetUtcNow() : resultat.MesureLe,
            _lireFuseau(),
            _horloge);
        resultat.AVerifierSurLePoste = resultat.Niveau == Niveau.AVerifierSurLePoste;
        return resultat;
    }

    private DateTimeOffset MaintenantCabinet() =>
        FuseauCabinet.Convertir(_horloge.GetUtcNow(), _lireFuseau(), _horloge);
}
