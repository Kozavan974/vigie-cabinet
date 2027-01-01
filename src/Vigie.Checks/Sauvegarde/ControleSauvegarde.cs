using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Sauvegarde;

public abstract class ControleSauvegarde : IControle
{
    private readonly ISourceFaitsSauvegarde _source;
    private readonly TimeProvider _horloge;

    protected ControleSauvegarde(ISourceFaitsSauvegarde source, TimeProvider? horloge = null)
    {
        _source = source;
        _horloge = horloge ?? TimeProvider.System;
    }

    public abstract string Code { get; }

    public Groupe Groupe => Groupe.Sauvegarde;

    public Cout Cout => Cout.Leger;

    public Contexte Contexte => Contexte.Service;

    public RolePoste Roles => RolePoste.Serveur | RolePoste.PosteUnique;

    public Task<ResultatControle> ExecuterAsync(CancellationToken jeton)
    {
        jeton.ThrowIfCancellationRequested();
        try
        {
            var faits = _source.Lire();
            return Task.FromResult(Evaluer(faits, _horloge.GetUtcNow()));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return Task.FromResult(ResultatControle.NonVerifie(Code, Contexte, _horloge.GetUtcNow()));
        }
    }

    protected abstract ResultatControle Evaluer(FaitsSauvegarde faits, DateTimeOffset maintenant);

    protected ResultatControle Resultat(
        Niveau niveau,
        DateTimeOffset maintenant,
        Dictionary<string, object?> details) =>
        new(Code, niveau, maintenant, Contexte, aVerifierSurLePoste: false, details);

    protected static string CheminAffiche(FaitsSauvegarde faits, string? chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin))
        {
            return "";
        }

        return faits.HorsPoste ? CheminsFaits.AbregerUsers(chemin) : chemin;
    }
}
