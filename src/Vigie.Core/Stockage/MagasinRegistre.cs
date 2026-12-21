using System.Text.Json;

namespace Vigie.Core.Stockage;

internal sealed class MagasinRegistre
{
    private readonly CheminsStockage _chemins;
    private readonly LimitesStockage _limites;
    private readonly JournalTechnique _journal;
    private readonly TimeProvider _horloge;

    public MagasinRegistre(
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

    public RegistreRapports Registre { get; private set; } = RegistreRapports.Vide();

    public RegistreRapports Charger()
    {
        if (!File.Exists(_chemins.Registre))
        {
            var vide = RegistreRapports.Vide();
            Ecrire(vide);
            Registre = vide;
            return Registre;
        }

        Registre = ChargerFichier(_chemins.Registre) ?? Reprendre();
        RetirerExpires(12);
        return Registre;
    }

    public bool Ecrire(RegistreRapports registre)
    {
        ArgumentNullException.ThrowIfNull(registre);
        if (!registre.EstValide())
        {
            _journal.Noter("Ecriture du registre refusee : hors schema.");
            return false;
        }

        var json = JsonSerializer.Serialize(registre, OptionsJson.Indentees);
        var octets = System.Text.Encoding.UTF8.GetBytes(json);
        if (octets.Length > _limites.TailleMaxRegistre)
        {
            _journal.Noter("Ecriture du registre refusee : trop grand.");
            return false;
        }

        if (!EcritureSure.EcrireAtomique(_chemins.Registre, octets, _journal))
        {
            return false;
        }

        Registre = registre;
        return true;
    }

    public void RetirerExpires(int moisConservation)
    {
        var limite = _horloge.GetUtcNow().AddMonths(-moisConservation);
        var avant = Registre.Rapports.Count;
        Registre.Rapports.RemoveAll(r => r.Heure < limite);
        if (Registre.Rapports.Count != avant)
        {
            Ecrire(Registre);
        }
    }

    private RegistreRapports Reprendre()
    {
        if (File.Exists(_chemins.Registre))
        {
            EcritureSure.MettreDeCote(_chemins.Registre, _journal);
        }

        var bak = ChargerFichier(_chemins.Registre + EcritureSure.SuffixeSauvegarde);
        if (bak is not null)
        {
            _journal.Noter("Registre repris depuis la derniere copie valide.");
            Ecrire(bak);
            return bak;
        }

        var vide = RegistreRapports.Vide();
        if (File.Exists(_chemins.Registre + EcritureSure.SuffixeIllisible) || Directory.Exists(_chemins.Racine))
        {
            Ecrire(vide);
        }

        return vide;
    }

    private RegistreRapports? ChargerFichier(string chemin)
    {
        if (!File.Exists(chemin))
        {
            return null;
        }

        var texte = EcritureSure.LireTexte(chemin, _limites.TailleMaxRegistre, out var tropGrand);
        if (tropGrand || texte is null || !EcritureSure.JsonLisible(texte))
        {
            return null;
        }

        try
        {
            var registre = JsonSerializer.Deserialize<RegistreRapports>(texte, OptionsJson.Indentees);
            return registre is not null && registre.EstValide() ? registre : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
