using Vigie.Core.Budget;
using Vigie.Core.Stockage;

namespace Vigie.Core.Tests.Budget;

public sealed class EvaluateurBudgetTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 21, 10, 0, 0, TimeSpan.FromHours(4));

    [Fact]
    public void Constantes_de_production()
    {
        Assert.Equal(40 * LimitesStockage.OctetsParMo, LimitesBudget.MemoireServiceOctets);
        Assert.Equal(25 * LimitesStockage.OctetsParMo, LimitesBudget.MemoireIconeOctets);
        Assert.Equal(LimitesStockage.PlafondDonneesOctets, LimitesBudget.DisqueDonneesOctets);
        Assert.Equal(94_371_840, LimitesBudget.DisqueAlerteOctets);
        Assert.Equal(0.1, LimitesBudget.ProcesseurReposPourcent);
        Assert.Equal(TimeSpan.FromMinutes(2), LimitesBudget.DelaiInitial);
    }

    [Fact]
    public void Releve_nominal_sans_depassement()
    {
        var premier = EvaluateurBudget.Evaluer(Faits(T0, serviceMo: 20, iconeMo: 10, disqueMo: 12, cpuService: 1), null);
        var second = EvaluateurBudget.Evaluer(
            Faits(T0.AddMinutes(15), serviceMo: 20, iconeMo: 10, disqueMo: 12, cpuService: 1.05),
            premier);

        Assert.False(premier.AUnDepassement);
        Assert.Equal(EtatIndicateurBudget.Inconnu, premier.EtatProcesseur);
        Assert.False(second.AUnDepassement);
        Assert.Equal(EtatIndicateurBudget.Ok, second.EtatMemoireService);
        Assert.Equal(EtatIndicateurBudget.Ok, second.EtatMemoireIcone);
        Assert.Equal(EtatIndicateurBudget.Ok, second.EtatDisque);
        Assert.Equal(MethodeMemoireBudget.PrivateWorkingSet, second.MethodeMemoire);
        Assert.NotNull(second.ProcesseurPourcent);
        Assert.True(second.ProcesseurPourcent < LimitesBudget.ProcesseurReposPourcent);
    }

    [Fact]
    public void Service_a_40_Mo_est_un_depassement()
    {
        var releve = EvaluateurBudget.Evaluer(Faits(T0, serviceMo: 40, iconeMo: 10, disqueMo: 1), null);
        Assert.Equal(EtatIndicateurBudget.Depasse, releve.EtatMemoireService);
        Assert.True(releve.AUnDepassement);
    }

    [Fact]
    public void Service_a_0_Mo_n_est_pas_un_depassement()
    {
        var releve = EvaluateurBudget.Evaluer(Faits(T0, serviceMo: 0, iconeMo: 10, disqueMo: 1), null);
        Assert.Equal(EtatIndicateurBudget.Ok, releve.EtatMemoireService);
        Assert.Equal(0, releve.MemoireServiceMo);
        Assert.False(releve.AUnDepassement);
    }

    [Fact]
    public void Lecture_memoire_echouee_reste_inconnue()
    {
        var faits = new FaitsBudget(
            T0,
            new FaitsProcessusBudget(
                1,
                0,
                0,
                null,
                TimeSpan.Zero,
                MethodeMemoireBudget.PrivateWorkingSet,
                lectureReussie: false),
            icone: null,
            iconePresente: false,
            disqueDonneesOctets: LimitesStockage.OctetsParMo,
            processeursLogiques: 2);
        var releve = EvaluateurBudget.Evaluer(faits, null);
        Assert.Equal(EtatIndicateurBudget.Inconnu, releve.EtatMemoireService);
        Assert.Null(releve.MemoireServiceMo);
        Assert.False(releve.AUnDepassement);
    }

    [Fact]
    public void Icone_a_25_Mo_est_un_depassement()
    {
        var releve = EvaluateurBudget.Evaluer(Faits(T0, serviceMo: 10, iconeMo: 25, disqueMo: 1), null);
        Assert.Equal(EtatIndicateurBudget.Depasse, releve.EtatMemoireIcone);
    }

    [Fact]
    public void Disque_a_90_Mo_est_une_alerte_a_100_Mo_un_depassement()
    {
        var alerte = EvaluateurBudget.Evaluer(Faits(T0, 10, 10, 90), null);
        var plafond = EvaluateurBudget.Evaluer(Faits(T0, 10, 10, 100), null);
        Assert.Equal(EtatIndicateurBudget.Alerte, alerte.EtatDisque);
        Assert.Equal(EtatIndicateurBudget.Depasse, plafond.EtatDisque);
        Assert.True(alerte.AUnDepassement);
        Assert.True(plafond.AUnDepassement);
    }

    [Fact]
    public void Processeur_anormal_est_detecte()
    {
        var premier = EvaluateurBudget.Evaluer(Faits(T0, 10, 10, 1, cpuService: 0), null);
        var second = EvaluateurBudget.Evaluer(
            Faits(T0.AddSeconds(10), 10, 10, 1, cpuService: 2),
            premier);
        Assert.Equal(EtatIndicateurBudget.Depasse, second.EtatProcesseur);
        Assert.True(second.ProcesseurPourcent >= LimitesBudget.ProcesseurReposPourcent);
    }

    [Fact]
    public void Icone_absente_n_est_ni_erreur_ni_faux_positif()
    {
        var faits = new FaitsBudget(
            T0,
            Processus(1, 10, TimeSpan.FromSeconds(1)),
            icone: null,
            iconePresente: false,
            disqueDonneesOctets: LimitesStockage.OctetsParMo,
            processeursLogiques: 2);
        var releve = EvaluateurBudget.Evaluer(faits, null);
        Assert.False(releve.IconePresente);
        Assert.Equal(EtatIndicateurBudget.Inconnu, releve.EtatMemoireIcone);
        Assert.False(releve.AUnDepassement);
        Assert.Null(releve.MemoireIconeMo);
    }

    [Fact]
    public void Changement_de_pid_icone_rend_le_processeur_inconnu()
    {
        var premier = EvaluateurBudget.Evaluer(Faits(T0, 10, 10, 1, pidIcone: 7, cpuIcone: 1), null);
        var second = EvaluateurBudget.Evaluer(
            Faits(T0.AddMinutes(15), 10, 10, 1, pidIcone: 8, cpuIcone: 1.01),
            premier);
        Assert.Null(second.ProcesseurPourcent);
        Assert.Equal(EtatIndicateurBudget.Inconnu, second.EtatProcesseur);
        Assert.False(second.AUnDepassement);
    }

    [Fact]
    public void Delta_processeur_negatif_rend_le_processeur_inconnu()
    {
        var premier = EvaluateurBudget.Evaluer(Faits(T0, 10, 10, 1, cpuService: 5), null);
        var second = EvaluateurBudget.Evaluer(
            Faits(T0.AddMinutes(15), 10, 10, 1, cpuService: 4),
            premier);
        Assert.Null(second.ProcesseurPourcent);
        Assert.Equal(EtatIndicateurBudget.Inconnu, second.EtatProcesseur);
    }

    [Fact]
    public void Repli_memoire_est_trace()
    {
        var faits = new FaitsBudget(
            T0,
            new FaitsProcessusBudget(
                1,
                30 * LimitesStockage.OctetsParMo,
                20 * LimitesStockage.OctetsParMo,
                null,
                TimeSpan.Zero,
                MethodeMemoireBudget.RepliPrivateBytes,
                true),
            null,
            false,
            0,
            2);
        var releve = EvaluateurBudget.Evaluer(faits, null);
        Assert.Equal(MethodeMemoireBudget.RepliPrivateBytes, releve.MethodeMemoire);
        Assert.Equal(20, releve.MemoireServiceMo);
    }

    [Fact]
    public void Agregat_min_moyenne_max_et_json_sans_secret()
    {
        var a = EvaluateurBudget.Evaluer(Faits(T0, 10, 8, 4, cpuService: 0), null);
        var b = EvaluateurBudget.Evaluer(Faits(T0.AddSeconds(10), 20, 12, 6, cpuService: 0.001), a);
        var agregat = AgregatReleveLabo.Calculer([a, b]);
        Assert.Equal(10, agregat.MemoireServiceMo.Min);
        Assert.Equal(20, agregat.MemoireServiceMo.Max);
        Assert.Equal(15, agregat.MemoireServiceMo.Moyenne);
        var json = agregat.VersJson();
        Assert.Contains("methodeMemoire", json, StringComparison.Ordinal);
        Assert.Contains("privateWorkingSet", json, StringComparison.Ordinal);
        Assert.DoesNotContain("motDePasse", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("codeCabinet", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", json, StringComparison.OrdinalIgnoreCase);
    }

    private static FaitsBudget Faits(
        DateTimeOffset heure,
        double serviceMo,
        double iconeMo,
        double disqueMo,
        int pidService = 1,
        int pidIcone = 2,
        double cpuService = 0,
        double cpuIcone = 0) =>
        new(
            heure,
            Processus(pidService, serviceMo, TimeSpan.FromSeconds(cpuService)),
            Processus(pidIcone, iconeMo, TimeSpan.FromSeconds(cpuIcone)),
            iconePresente: true,
            disqueDonneesOctets: (long)(disqueMo * LimitesStockage.OctetsParMo),
            processeursLogiques: 2);

    private static FaitsProcessusBudget Processus(int pid, double mo, TimeSpan cpu) =>
        new(
            pid,
            (long)(mo * LimitesStockage.OctetsParMo),
            (long)(mo * LimitesStockage.OctetsParMo),
            (long)(mo * LimitesStockage.OctetsParMo),
            cpu,
            MethodeMemoireBudget.PrivateWorkingSet,
            true);
}
