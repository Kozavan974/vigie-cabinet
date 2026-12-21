namespace Vigie.Core.Protocole;

/// <summary>
/// Mode TLS de la liaison TCP 47851.
/// </summary>
public enum ModeLiaison
{
    /// <summary>Sans certificat client ; uniquement <c>appairage.*</c>.</summary>
    Appairage,

    /// <summary>TLS mutuel ; tous les types hors appairage.</summary>
    Cabinet,
}
