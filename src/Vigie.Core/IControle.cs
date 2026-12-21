namespace Vigie.Core;

public interface IControle
{
    string Code { get; }

    Groupe Groupe { get; }

    Cout Cout { get; }

    Contexte Contexte { get; }

    RolePoste Roles { get; }

    Task<ResultatControle> ExecuterAsync(CancellationToken jeton);
}
