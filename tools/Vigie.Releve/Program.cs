using System.Globalization;
using Vigie.Core.Budget;
using Vigie.Core.Stockage;
using Vigie.Service.Budget;

namespace Vigie.Releve;

internal static class Program
{
    private const int Succes = 0;
    private const int ArgumentsInvalides = 1;
    private const int AccesServiceRefuse = 2;
    private const int ApplicationResiduelle = 3;
    private const int ServiceAbsent = 4;

    public static int Main(string[] args)
    {
        if (!AnalyseurArguments.EssayerLire(args, out var options, out var erreur))
        {
            Console.Error.WriteLine(erreur);
            Console.Error.WriteLine(
                "Usage : Vigie.Releve [--duree 24h] [--intervalle 10s] [--sortie releve.json] [--racine chemin] [--apres-fermeture-fenetre]");
            return ArgumentsInvalides;
        }

        if (options.ApresFermetureFenetre)
        {
            return VerifierFenetreFermee();
        }

        return Observer(options);
    }

    private static int VerifierFenetreFermee()
    {
        if (SondeMetriquesWindows.ProcessusApplicationPresent())
        {
            Console.Error.WriteLine(
                "La fenetre Vigie est encore ouverte. Fermez-la completement, puis relancez ce controle.");
            return ApplicationResiduelle;
        }

        Console.WriteLine("Aucun processus Vigie.App restant.");
        return Succes;
    }

    private static int Observer(OptionsReleve options)
    {
        var racine = options.Racine ?? MagasinVigie.RacineParDefaut;
        var sonde = new SondeMetriquesWindows(
            racine,
            TimeProvider.System,
            serviceEstProcessusCourant: false,
            inclureApplication: true);

        var releves = new List<ReleveBudget>();
        ReleveBudget? precedent = null;
        var fin = DateTimeOffset.Now + options.Duree;

        while (true)
        {
            FaitsBudget faits;
            try
            {
                faits = sonde.Lire();
            }
            catch (Exception)
            {
                Console.Error.WriteLine("Le releve n'a pas pu etre lu. Reessayez, ou demandez a la maintenance.");
                return AccesServiceRefuse;
            }

            if (faits.AccesServiceRefuse)
            {
                Console.Error.WriteLine(
                    "Impossible de lire la consommation du service Vigie. Relancez cet outil en tant qu'administrateur.");
                return AccesServiceRefuse;
            }

            if (faits.Service is null)
            {
                Console.Error.WriteLine("Le service Vigie n'est pas en cours d'execution.");
                return ServiceAbsent;
            }

            var releve = EvaluateurBudget.Evaluer(faits, precedent);
            releves.Add(releve);
            precedent = releve;

            if (DateTimeOffset.Now >= fin || options.Duree <= TimeSpan.Zero)
            {
                break;
            }

            Thread.Sleep(options.Intervalle);
        }

        var agregat = AgregatReleveLabo.Calculer(releves);
        var json = agregat.VersJson();
        if (!string.IsNullOrWhiteSpace(options.Sortie))
        {
            File.WriteAllText(options.Sortie, json);
        }

        Console.WriteLine(json);
        return Succes;
    }
}

internal sealed class OptionsReleve
{
    public TimeSpan Duree { get; init; }

    public TimeSpan Intervalle { get; init; } = LimitesBudget.IntervalleLabo;

    public string? Sortie { get; init; }

    public string? Racine { get; init; }

    public bool ApresFermetureFenetre { get; init; }
}

internal static class AnalyseurArguments
{
    public static bool EssayerLire(string[] args, out OptionsReleve options, out string erreur)
    {
        options = new OptionsReleve();
        erreur = "";
        var duree = TimeSpan.Zero;
        var intervalle = LimitesBudget.IntervalleLabo;
        string? sortie = null;
        string? racine = null;
        var apresFermeture = false;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg is "--apres-fermeture-fenetre")
            {
                apresFermeture = true;
                continue;
            }

            if (i + 1 >= args.Length)
            {
                erreur = "Argument incomplet : " + arg;
                return false;
            }

            var valeur = args[++i];
            switch (arg)
            {
                case "--duree":
                    if (!EssayerDuree(valeur, out duree))
                    {
                        erreur = "Duree illisible.";
                        return false;
                    }

                    break;
                case "--intervalle":
                    if (!EssayerDuree(valeur, out intervalle) || intervalle <= TimeSpan.Zero)
                    {
                        erreur = "Intervalle illisible.";
                        return false;
                    }

                    break;
                case "--sortie":
                    sortie = valeur;
                    break;
                case "--racine":
                    racine = valeur;
                    break;
                default:
                    erreur = "Argument inconnu : " + arg;
                    return false;
            }
        }

        options = new OptionsReleve
        {
            Duree = duree,
            Intervalle = intervalle,
            Sortie = sortie,
            Racine = racine,
            ApresFermetureFenetre = apresFermeture,
        };
        return true;
    }

    internal static bool EssayerDuree(string texte, out TimeSpan duree)
    {
        duree = TimeSpan.Zero;
        if (string.IsNullOrWhiteSpace(texte))
        {
            return false;
        }

        texte = texte.Trim();
        if (TimeSpan.TryParse(texte, CultureInfo.InvariantCulture, out duree))
        {
            return true;
        }

        var unite = texte[^1];
        if (!double.TryParse(texte[..^1], CultureInfo.InvariantCulture, out var nombre) || nombre < 0)
        {
            return false;
        }

        duree = unite switch
        {
            's' or 'S' => TimeSpan.FromSeconds(nombre),
            'm' or 'M' => TimeSpan.FromMinutes(nombre),
            'h' or 'H' => TimeSpan.FromHours(nombre),
            'd' or 'D' => TimeSpan.FromDays(nombre),
            _ => TimeSpan.Zero,
        };
        return duree > TimeSpan.Zero || (nombre == 0 && unite is 's' or 'S' or 'm' or 'M' or 'h' or 'H' or 'd' or 'D');
    }
}
