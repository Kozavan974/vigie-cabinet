namespace Vigie.App.Services;

public sealed class EtatLocalLu
{
    public bool ServiceJoignable { get; init; }

    public bool ServeurJoignable { get; init; } = true;

    public string NomPoste { get; init; } = "";

    public string NomCabinet { get; init; } = "";

    public string Role { get; init; } = "posteCabinet";

    public IReadOnlyList<PosteLu> Postes { get; init; } = [];
}

public sealed class PosteLu
{
    public string NomPoste { get; init; } = "";

    public string Role { get; init; } = "posteCabinet";

    public string Etat { get; init; } = "injoignable";

    public bool SessionOuverte { get; init; }

    public string? DernierContact { get; init; }
}
