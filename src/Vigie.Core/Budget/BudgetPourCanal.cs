namespace Vigie.Core.Budget;

public static class BudgetPourCanal
{
    public static Dictionary<string, object?> Depuis(ReleveBudget? releve)
    {
        if (releve is null)
        {
            return new Dictionary<string, object?>
            {
                ["disponible"] = false,
            };
        }

        return new Dictionary<string, object?>
        {
            ["disponible"] = true,
            ["methodeMemoire"] = releve.MethodeMemoire,
            ["memoireServiceMo"] = Arrondi(releve.MemoireServiceMo),
            ["memoireIconeMo"] = Arrondi(releve.MemoireIconeMo),
            ["processeurPourcent"] = releve.ProcesseurPourcent is double cpu ? Math.Round(cpu, 4) : null,
            ["disqueDonneesMo"] = Math.Round(releve.DisqueDonneesMo, 3),
            ["etatMemoireService"] = releve.EtatMemoireService,
            ["etatMemoireIcone"] = releve.EtatMemoireIcone,
            ["etatDisque"] = releve.EtatDisque,
            ["etatProcesseur"] = releve.EtatProcesseur,
        };
    }

    private static double? Arrondi(double? valeur) =>
        valeur is double v ? Math.Round(v, 3) : null;
}
