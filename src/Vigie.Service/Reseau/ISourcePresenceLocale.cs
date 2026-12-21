namespace Vigie.Service.Reseau;

/// <summary>
/// Source de la liste des postes et de la joignabilité du serveur pour le canal local.
/// </summary>
public interface ISourcePresenceLocale
{
    IReadOnlyList<EntreePostePresence> ListerPostes();

    bool ServeurJoignable { get; }
}
