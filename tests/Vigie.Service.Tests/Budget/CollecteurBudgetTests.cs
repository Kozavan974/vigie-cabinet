using Vigie.Core.Budget;
using Vigie.Core.Stockage;
using Vigie.Service.Budget;

namespace Vigie.Service.Tests.Budget;

public sealed class CollecteurBudgetTests
{
    [Fact]
    public void Releve_nominal_n_ecrit_pas_dans_le_journal()
    {
        using var dossier = new DossierEssai();
        var magasin = MagasinVigie.Ouvrir(dossier.Racine);
        var horloge = new HorlogeControlee();
        var sonde = new SondeBudgetEssai { Horloge = horloge };
        using var collecteur = new CollecteurBudget(
            sonde,
            magasin,
            horloge,
            TimeSpan.Zero,
            TimeSpan.FromHours(1));

        collecteur.ReleverUneFois();
        horloge.Avancer(TimeSpan.FromMinutes(15));
        sonde.AvancerCpu(TimeSpan.FromMilliseconds(1));
        collecteur.ReleverUneFois();

        Assert.NotNull(collecteur.DernierReleve);
        Assert.False(collecteur.DernierReleve!.AUnDepassement);
        Assert.Empty(LireJournal(dossier.Racine));
    }

    [Fact]
    public void Depassement_service_ecrit_une_seule_trace()
    {
        using var dossier = new DossierEssai();
        var magasin = MagasinVigie.Ouvrir(dossier.Racine);
        var sonde = new SondeBudgetEssai { MemoireServiceMo = 40 };
        using var collecteur = new CollecteurBudget(sonde, magasin, TimeProvider.System, TimeSpan.Zero);

        collecteur.ReleverUneFois();
        collecteur.ReleverUneFois();

        var lignes = LireJournal(dossier.Racine);
        Assert.Single(lignes);
        Assert.Contains("Budget depasse", lignes[0], StringComparison.Ordinal);
        Assert.Contains("service", lignes[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Depassement_icone_disque_et_processeur()
    {
        using var dossier = new DossierEssai();
        var magasin = MagasinVigie.Ouvrir(dossier.Racine);
        var sonde = new SondeBudgetEssai { MemoireIconeMo = 25, IconePresente = true };
        using var collecteur = new CollecteurBudget(sonde, magasin, TimeProvider.System, TimeSpan.Zero);
        collecteur.ReleverUneFois();
        Assert.Contains("icone", Assert.Single(LireJournal(dossier.Racine)), StringComparison.Ordinal);

        using var dossierDisque = new DossierEssai();
        var magasinDisque = MagasinVigie.Ouvrir(dossierDisque.Racine);
        var sondeDisque = new SondeBudgetEssai { DisqueMo = 90 };
        using var collecteurDisque = new CollecteurBudget(sondeDisque, magasinDisque, TimeProvider.System, TimeSpan.Zero);
        collecteurDisque.ReleverUneFois();
        Assert.Contains("donnees", Assert.Single(LireJournal(dossierDisque.Racine)), StringComparison.Ordinal);

        using var dossierCpu = new DossierEssai();
        var magasinCpu = MagasinVigie.Ouvrir(dossierCpu.Racine);
        var horloge = new HorlogeControlee();
        var sondeCpu = new SondeBudgetEssai { Horloge = horloge };
        using var collecteurCpu = new CollecteurBudget(sondeCpu, magasinCpu, horloge, TimeSpan.Zero);
        collecteurCpu.ReleverUneFois();
        horloge.Avancer(TimeSpan.FromSeconds(10));
        sondeCpu.AvancerCpu(TimeSpan.FromSeconds(2));
        collecteurCpu.ReleverUneFois();
        var ligneCpu = Assert.Single(LireJournal(dossierCpu.Racine));
        Assert.Contains("processeur", ligneCpu, StringComparison.Ordinal);
        Assert.Contains("service 12 Mo", ligneCpu, StringComparison.Ordinal);
        Assert.Contains("privateWorkingSet", ligneCpu, StringComparison.Ordinal);
    }

    [Fact]
    public void Icone_absente_ne_journalise_rien()
    {
        using var dossier = new DossierEssai();
        var magasin = MagasinVigie.Ouvrir(dossier.Racine);
        var sonde = new SondeBudgetEssai { IconePresente = false };
        using var collecteur = new CollecteurBudget(sonde, magasin, TimeProvider.System, TimeSpan.Zero);
        collecteur.ReleverUneFois();
        Assert.False(collecteur.DernierReleve!.IconePresente);
        Assert.Empty(LireJournal(dossier.Racine));
    }

    [Fact]
    public void Erreur_de_sonde_ne_fait_pas_tomber_le_collecteur()
    {
        using var dossier = new DossierEssai();
        var magasin = MagasinVigie.Ouvrir(dossier.Racine);
        var sonde = new SondeBudgetEssai { Lever = true };
        using var collecteur = new CollecteurBudget(sonde, magasin, TimeProvider.System, TimeSpan.Zero);
        collecteur.ReleverUneFois();
        Assert.Null(collecteur.DernierReleve);
        Assert.Contains(LireJournal(dossier.Racine), l => l.Contains("incomplet", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Premier_releve_attend_le_delai_initial()
    {
        using var dossier = new DossierEssai();
        var magasin = MagasinVigie.Ouvrir(dossier.Racine);
        var horloge = new HorlogeControlee();
        var sonde = new SondeBudgetEssai { Horloge = horloge };
        using var collecteur = new CollecteurBudget(
            sonde,
            magasin,
            horloge,
            TimeSpan.FromMinutes(2),
            TimeSpan.FromMinutes(15));
        collecteur.Demarrer();

        await Task.Delay(50);
        Assert.Null(collecteur.DernierReleve);

        horloge.Avancer(TimeSpan.FromMinutes(2));
        await Attendre(() => collecteur.DernierReleve is not null);
        Assert.NotNull(collecteur.DernierReleve);
    }

    [Fact]
    public void Repli_memoire_note_une_fois_la_methode()
    {
        using var dossier = new DossierEssai();
        var magasin = MagasinVigie.Ouvrir(dossier.Racine);
        var sonde = new SondeBudgetEssai { Methode = MethodeMemoireBudget.RepliPrivateBytes };
        using var collecteur = new CollecteurBudget(sonde, magasin, TimeProvider.System, TimeSpan.Zero);
        collecteur.ReleverUneFois();
        collecteur.ReleverUneFois();
        var lignes = LireJournal(dossier.Racine);
        Assert.Single(lignes);
        Assert.Contains("repli", lignes[0], StringComparison.Ordinal);
    }

    private static async Task Attendre(Func<bool> condition)
    {
        var limite = DateTime.UtcNow.AddSeconds(3);
        while (!condition() && DateTime.UtcNow < limite)
        {
            await Task.Delay(20);
        }
    }

    private static IReadOnlyList<string> LireJournal(string racine)
    {
        var dossier = Path.Combine(racine, "journaux");
        if (!Directory.Exists(dossier))
        {
            return [];
        }

        return Directory.GetFiles(dossier)
            .SelectMany(File.ReadAllLines)
            .Where(l => l.Contains("Budget", StringComparison.Ordinal) || l.Contains("Releve budget", StringComparison.Ordinal))
            .ToList();
    }
}

internal sealed class SondeBudgetEssai : ISondeMetriquesBudget
{
    public double MemoireServiceMo { get; set; } = 12;

    public double MemoireIconeMo { get; set; } = 8;

    public double DisqueMo { get; set; } = 5;

    public bool IconePresente { get; set; }

    public bool Lever { get; set; }

    public string Methode { get; set; } = MethodeMemoireBudget.PrivateWorkingSet;

    public TimeProvider Horloge { get; set; } = TimeProvider.System;

    public int PidService { get; set; } = 11;

    public int PidIcone { get; set; } = 22;

    private TimeSpan _cpuService;

    private TimeSpan _cpuIcone;

    public void AvancerCpu(TimeSpan delta)
    {
        _cpuService += delta;
        _cpuIcone += delta;
    }

    public FaitsBudget Lire()
    {
        if (Lever)
        {
            throw new InvalidOperationException("acces");
        }

        var maintenant = Horloge.GetLocalNow();
        return new FaitsBudget(
            maintenant,
            Processus(PidService, MemoireServiceMo, _cpuService),
            IconePresente ? Processus(PidIcone, MemoireIconeMo, _cpuIcone) : null,
            IconePresente,
            (long)(DisqueMo * LimitesStockage.OctetsParMo),
            2);
    }

    private FaitsProcessusBudget Processus(int pid, double mo, TimeSpan cpu)
    {
        var octets = (long)(mo * LimitesStockage.OctetsParMo);
        long? residente = Methode == MethodeMemoireBudget.PrivateWorkingSet ? octets : null;
        return new FaitsProcessusBudget(pid, octets, octets, residente, cpu, Methode, true);
    }
}
