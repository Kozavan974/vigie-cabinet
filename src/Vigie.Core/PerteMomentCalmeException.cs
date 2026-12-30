namespace Vigie.Core;

/// <summary>
/// Une passe lourde s'arrête parce que le poste n'est plus calme.
/// Ce n'est ni un arrêt du service, ni un délai de contrôle dépassé.
/// </summary>
public sealed class PerteMomentCalmeException : OperationCanceledException
{
    public PerteMomentCalmeException()
        : base("Le moment calme est perdu.")
    {
    }

    public PerteMomentCalmeException(CancellationToken jeton)
        : base("Le moment calme est perdu.", jeton)
    {
    }
}
