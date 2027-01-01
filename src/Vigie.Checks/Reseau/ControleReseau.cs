using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Reseau;

public abstract class ControleReseau : IControle
{
    private readonly ISourceFaitsReseau _source;
    private readonly TimeProvider _horloge;

    protected ControleReseau(ISourceFaitsReseau source, TimeProvider? horloge = null)
    {
        _source = source;
        _horloge = horloge ?? TimeProvider.System;
    }

    public abstract string Code { get; }

    public Groupe Groupe => Groupe.Reseau;

    public Cout Cout => Cout.Leger;

    public abstract Contexte Contexte { get; }

    public abstract RolePoste Roles { get; }

    public Task<ResultatControle> ExecuterAsync(CancellationToken jeton)
    {
        jeton.ThrowIfCancellationRequested();
        try
        {
            var faits = _source.Lire(Cout);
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

    protected abstract ResultatControle Evaluer(FaitsReseau faits, DateTimeOffset maintenant);

    protected ResultatControle Resultat(
        Niveau niveau,
        DateTimeOffset maintenant,
        Dictionary<string, object?> details) =>
        new(Code, niveau, maintenant, Contexte, aVerifierSurLePoste: false, details);
}
