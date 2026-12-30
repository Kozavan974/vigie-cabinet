namespace Vigie.Core.Stockage;

/// <summary>
/// Stockage local de Vigie. Racine injectable, défaut C:\ProgramData\Vigie\.
/// </summary>
public sealed class MagasinVigie
{
    private readonly CheminsStockage _chemins;
    private readonly LimitesStockage _limites;
    private readonly MagasinEtat _magasinEtat;
    private readonly MagasinHistorique _historique;
    private readonly MagasinResultats _resultats;
    private readonly MagasinRegistre _registre;
    private readonly MagasinCopies _copies;
    private readonly BudgetDonnees _budget;

    private MagasinVigie(
        CheminsStockage chemins,
        LimitesStockage limites,
        JournalTechnique journal,
        CoffreSecrets secrets,
        MagasinEtat magasinEtat,
        MagasinHistorique historique,
        MagasinResultats resultats,
        MagasinRegistre registre,
        MagasinCopies copies,
        BudgetDonnees budget)
    {
        _chemins = chemins;
        _limites = limites;
        Journal = journal;
        Secrets = secrets;
        _magasinEtat = magasinEtat;
        _historique = historique;
        _resultats = resultats;
        _registre = registre;
        _copies = copies;
        _budget = budget;
    }

    public string Racine => _chemins.Racine;

    public string DossierAutorite => _chemins.Autorite;

    public LimitesStockage Limites => _limites;

    public JournalTechnique Journal { get; }

    public CoffreSecrets Secrets { get; }

    public EtatPoste Etat => _magasinEtat.Etat;

    public RegistreRapports Registre => _registre.Registre;

    public static string RacineParDefaut => CheminsStockage.RacineParDefaut;

    public static MagasinVigie Ouvrir(
        string? cheminRacine = null,
        LimitesStockage? limites = null,
        TimeProvider? horloge = null)
    {
        var chemins = new CheminsStockage(cheminRacine ?? CheminsStockage.RacineParDefaut);
        var limitesEffectives = limites ?? LimitesStockage.Production;
        var horlogeEffective = horloge ?? TimeProvider.System;
        chemins.CreerArborescence();
        EcritureSure.SupprimerTemporaires(chemins.Racine);

        var journal = new JournalTechnique(chemins.Journaux, limitesEffectives, horlogeEffective);
        var secrets = new CoffreSecrets(chemins, journal);
        var magasinEtat = new MagasinEtat(chemins, limitesEffectives, journal);
        magasinEtat.Charger();
        var historique = new MagasinHistorique(chemins, limitesEffectives, journal, horlogeEffective);
        var resultats = new MagasinResultats(
            chemins,
            limitesEffectives,
            journal,
            horlogeEffective,
            () => magasinEtat.Etat.Cabinet.Fuseau);
        var registre = new MagasinRegistre(chemins, limitesEffectives, journal, horlogeEffective);
        registre.Charger();
        var copies = new MagasinCopies(chemins, limitesEffectives, journal, horlogeEffective, secrets, magasinEtat);
        copies.Verifier();
        var budget = new BudgetDonnees(chemins, limitesEffectives, journal, resultats, horlogeEffective);

        return new MagasinVigie(
            chemins,
            limitesEffectives,
            journal,
            secrets,
            magasinEtat,
            historique,
            resultats,
            registre,
            copies,
            budget);
    }

    public bool EcrireEtat(EtatPoste etat) => _magasinEtat.Ecrire(etat);

    public EtatPoste RechargerEtat() => _magasinEtat.Charger();

    /// <summary>
    /// Relit etat.json, applique la modification, puis réécrit. Évite d’écraser
    /// un appairage enregistré par un autre processus.
    /// </summary>
    public bool MettreAJourEtat(Action<EtatPoste> mutation) => _magasinEtat.MettreAJour(mutation);

    public bool AjouterHistorique(LigneHistorique ligne)
    {
        var ok = _historique.Ajouter(ligne, Etat.Cabinet.Fuseau);
        if (ok)
        {
            ControlerBudget();
        }

        return ok;
    }

    public IReadOnlyList<LigneHistorique> LireHistorique() => _historique.LireTout();

    public ResultatStocke EnregistrerResultat(ResultatStocke resultat) => _resultats.Enregistrer(resultat);

    public IReadOnlyList<ResultatStocke> EnregistrerResultats(IReadOnlyList<ResultatStocke> resultats) =>
        _resultats.EnregistrerLot(resultats);

    public ResultatStocke LireDernierResultat(string nomPoste, string code) =>
        _resultats.LireDernier(nomPoste, code);

    public IReadOnlyList<ResultatStocke> LireDerniersResultats(string nomPoste) =>
        _resultats.LireDerniers(nomPoste);

    public IReadOnlyList<ResultatStocke> LireLignesResultats(string nomPoste, string jour) =>
        _resultats.LireLignesDatees(nomPoste, jour);

    public bool EcrireRegistre(RegistreRapports registre) => _registre.Ecrire(registre);

    public bool EnregistrerCopie(string nomFichier, ReadOnlySpan<byte> contenu) =>
        _copies.Enregistrer(nomFichier, contenu);

    public IReadOnlyList<string> VersionsCopie(string nomFichier) => _copies.Versions(nomFichier);

    public string? DerniereCopieLisible(string nomFichier) => _copies.DerniereLisible(nomFichier);

    public ResultatBudget ControlerBudget() => _budget.Controler();

    public long MesurerBudget() => _budget.Mesurer();

    public void EffacerHistoriqueExpire() => _historique.EffacerExpire(Etat.Cabinet.Fuseau);

    public void ControlerMomentCalme()
    {
        EffacerHistoriqueExpire();
        ControlerBudget();
        _registre.RetirerExpires(Etat.Cabinet.ConservationRapportsMois);
    }
}
