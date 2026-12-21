namespace Vigie.Core;

[Flags]
public enum RolePoste
{
    Aucun = 0,
    Serveur = 1,
    PosteCabinet = 2,
    PosteADistance = 4,
    PosteAccesDistant = 8,
    PosteUnique = 16,
    Tous = Serveur | PosteCabinet | PosteADistance | PosteAccesDistant | PosteUnique,
}
