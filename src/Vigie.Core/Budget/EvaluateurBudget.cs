namespace Vigie.Core.Budget;

/// <summary>
/// Évaluation pure des seuils. Aucun accès au système.
/// </summary>
public static class EvaluateurBudget
{
    public static ReleveBudget Evaluer(FaitsBudget faits, ReleveBudget? precedent)
    {
        ArgumentNullException.ThrowIfNull(faits);

        var methode = faits.Service?.MethodeMemoire
            ?? faits.Icone?.MethodeMemoire
            ?? MethodeMemoireBudget.PrivateWorkingSet;

        var etatService = EvaluerMemoire(faits.Service, LimitesBudget.MemoireServiceOctets);
        var etatIcone = faits.IconePresente
            ? EvaluerMemoire(faits.Icone, LimitesBudget.MemoireIconeOctets)
            : EtatIndicateurBudget.Inconnu;
        var etatDisque = EvaluerDisque(faits.DisqueDonneesOctets);
        var cpu = CalculerProcesseur(faits, precedent);
        var etatCpu = cpu is null
            ? EtatIndicateurBudget.Inconnu
            : cpu.Value >= LimitesBudget.ProcesseurReposPourcent
                ? EtatIndicateurBudget.Depasse
                : EtatIndicateurBudget.Ok;

        return new ReleveBudget(
            faits.Horodatage,
            methode,
            faits.Service,
            faits.IconePresente ? faits.Icone : null,
            faits.IconePresente,
            faits.DisqueDonneesOctets,
            cpu,
            etatService,
            etatIcone,
            etatDisque,
            etatCpu,
            faits.AccesServiceRefuse,
            faits.ProcessusApplicationPresent,
            faits.Service?.Pid,
            faits.IconePresente ? faits.Icone?.Pid : null,
            faits.Service is { LectureReussie: true } s ? s.TempsProcesseur : null,
            faits.IconePresente && faits.Icone is { LectureReussie: true } i ? i.TempsProcesseur : null);
    }

    private static string EvaluerMemoire(FaitsProcessusBudget? processus, long seuilOctets)
    {
        if (processus is not { LectureReussie: true })
        {
            return EtatIndicateurBudget.Inconnu;
        }

        return processus.MemoireBudgetOctets >= seuilOctets
            ? EtatIndicateurBudget.Depasse
            : EtatIndicateurBudget.Ok;
    }

    private static string EvaluerDisque(long octets)
    {
        if (octets >= LimitesBudget.DisqueDonneesOctets)
        {
            return EtatIndicateurBudget.Depasse;
        }

        if (octets >= LimitesBudget.DisqueAlerteOctets)
        {
            return EtatIndicateurBudget.Alerte;
        }

        return EtatIndicateurBudget.Ok;
    }

    private static double? CalculerProcesseur(FaitsBudget faits, ReleveBudget? precedent)
    {
        if (precedent is null)
        {
            return null;
        }

        if (faits.ProcesseursLogiques <= 0)
        {
            return null;
        }

        var ecoule = faits.Horodatage - precedent.Horodatage;
        if (ecoule <= TimeSpan.Zero)
        {
            return null;
        }

        if (faits.Service is not { LectureReussie: true } service
            || precedent.PidService is not int pidService
            || service.Pid != pidService
            || precedent.TempsProcesseurService is not TimeSpan tempsServicePrecedent)
        {
            return null;
        }

        var deltaService = service.TempsProcesseur - tempsServicePrecedent;
        if (deltaService < TimeSpan.Zero)
        {
            return null;
        }

        var deltaTotal = deltaService;

        if (faits.IconePresente || precedent.IconePresente)
        {
            if (!faits.IconePresente
                || !precedent.IconePresente
                || faits.Icone is not { LectureReussie: true } icone
                || precedent.PidIcone is not int pidIcone
                || icone.Pid != pidIcone
                || precedent.TempsProcesseurIcone is not TimeSpan tempsIconePrecedent)
            {
                return null;
            }

            var deltaIcone = icone.TempsProcesseur - tempsIconePrecedent;
            if (deltaIcone < TimeSpan.Zero)
            {
                return null;
            }

            deltaTotal += deltaIcone;
        }

        var pourcent = deltaTotal.TotalSeconds / ecoule.TotalSeconds / faits.ProcesseursLogiques * 100d;
        if (double.IsNaN(pourcent) || double.IsInfinity(pourcent) || pourcent < 0)
        {
            return null;
        }

        return pourcent;
    }
}
