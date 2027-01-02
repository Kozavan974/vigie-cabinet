using Vigie.Core;
using Vigie.Core.Faits;

namespace Vigie.Checks.Teleservices;

public abstract class ControleTeleservices : IControle
{
    private readonly ISourceFaitsTeleservices _source;
    private readonly TimeProvider _horloge;

    protected ControleTeleservices(ISourceFaitsTeleservices source, TimeProvider? horloge = null)
    {
        _source = source;
        _horloge = horloge ?? TimeProvider.System;
    }

    public abstract string Code { get; }

    public Groupe Groupe => Groupe.Teleservices;

    public Cout Cout => Cout.Leger;

    public Contexte Contexte => Contexte.Service;

    public RolePoste Roles => RolePoste.Tous;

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

    protected abstract ResultatControle Evaluer(FaitsTeleservices faits, DateTimeOffset maintenant);

    protected ResultatControle Resultat(
        Niveau niveau,
        DateTimeOffset maintenant,
        Dictionary<string, object?> details) =>
        new(Code, niveau, maintenant, Contexte, aVerifierSurLePoste: false, details);
}
