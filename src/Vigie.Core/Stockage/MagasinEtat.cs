using System.Text.Json;

namespace Vigie.Core.Stockage;

internal sealed class MagasinEtat
{
    private readonly CheminsStockage _chemins;
    private readonly LimitesStockage _limites;
    private readonly JournalTechnique _journal;

    public MagasinEtat(CheminsStockage chemins, LimitesStockage limites, JournalTechnique journal)
    {
        _chemins = chemins;
        _limites = limites;
        _journal = journal;
    }

    public EtatPoste Etat { get; private set; } = EtatPoste.CreerDefaut();

    public EtatPoste Charger()
    {
        using var verrou = VerrouEtat.Prendre(_chemins.Racine, _journal);
        return ChargerSansVerrou();
    }

    public bool Ecrire(EtatPoste etat)
    {
        ArgumentNullException.ThrowIfNull(etat);
        using var verrou = VerrouEtat.Prendre(_chemins.Racine, _journal);
        if (verrou is null)
        {
            return false;
        }

        return EcrireSansVerrou(etat);
    }

    public bool MettreAJour(Action<EtatPoste> mutation)
    {
        ArgumentNullException.ThrowIfNull(mutation);
        using var verrou = VerrouEtat.Prendre(_chemins.Racine, _journal);
        if (verrou is null)
        {
            return false;
        }

        ChargerSansVerrou();
        mutation(Etat);
        return EcrireSansVerrou(Etat);
    }

    private EtatPoste ChargerSansVerrou()
    {
        if (!File.Exists(_chemins.Etat))
        {
            var defaut = EtatPoste.CreerDefaut();
            EcrireSansVerrou(defaut);
            Etat = defaut;
            return Etat;
        }

        var charge = ChargerFichier(_chemins.Etat);
        Etat = charge ?? Reprendre();
        return Etat;
    }

    private bool EcrireSansVerrou(EtatPoste etat)
    {
        ArgumentNullException.ThrowIfNull(etat);
        if (!etat.EstValide())
        {
            _journal.Noter("Ecriture de etat.json refusee : hors schema.");
            return false;
        }

        var json = JsonSerializer.Serialize(etat, OptionsJson.Indentees);
        using (var document = JsonDocument.Parse(json))
        {
            if (FiltreSecrets.ContientSecretEnClair(document.RootElement))
            {
                _journal.Noter("Ecriture de etat.json refusee : secret en clair.");
                return false;
            }
        }

        var octets = System.Text.Encoding.UTF8.GetBytes(json);
        if (octets.Length > _limites.TailleMaxEtat)
        {
            _journal.Noter("Ecriture de etat.json refusee : trop grand.");
            return false;
        }

        if (!EcritureSure.EcrireAtomique(_chemins.Etat, octets, _journal))
        {
            return false;
        }

        Etat = etat;
        return true;
    }

    private EtatPoste Reprendre()
    {
        if (File.Exists(_chemins.Etat))
        {
            EcritureSure.MettreDeCote(_chemins.Etat, _journal);
        }

        var bak = _chemins.Etat + EcritureSure.SuffixeSauvegarde;
        var depuisBak = ChargerFichier(bak);
        if (depuisBak is not null)
        {
            _journal.Noter("Etat repris depuis la derniere copie valide.");
            EcrireSansVerrou(depuisBak);
            return depuisBak;
        }

        _journal.Noter("Etat remplace par les valeurs par defaut.");
        var defaut = EtatPoste.CreerDefaut();
        EcrireSansVerrou(defaut);
        return defaut;
    }

    private EtatPoste? ChargerFichier(string chemin)
    {
        if (!File.Exists(chemin))
        {
            return null;
        }

        var texte = EcritureSure.LireTexte(chemin, _limites.TailleMaxEtat, out var tropGrand);
        if (tropGrand || texte is null || !EcritureSure.JsonLisible(texte))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(texte);
            if (FiltreSecrets.ContientSecretEnClair(document.RootElement))
            {
                _journal.Noter("Fichier d'etat refuse : secret en clair.");
                return null;
            }

            var etat = JsonSerializer.Deserialize<EtatPoste>(texte, OptionsJson.Indentees);
            if (etat is null || !etat.EstValide())
            {
                return null;
            }

            return etat;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
