namespace Vigie.Core;

/// <summary>
/// Contexte d'une passe de contrôles : rôle du poste, session, lancement à distance.
/// </summary>
public sealed class ContexteExecution
{
    public static ContexteExecution Defaut { get; } = new(RolePoste.Tous, sessionOuverte: true, lanceADistance: false);

    public ContexteExecution(RolePoste role, bool sessionOuverte, bool lanceADistance)
    {
        Role = role;
        SessionOuverte = sessionOuverte;
        LanceADistance = lanceADistance;
    }

    public RolePoste Role { get; }

    public bool SessionOuverte { get; }

    public bool LanceADistance { get; }
}
