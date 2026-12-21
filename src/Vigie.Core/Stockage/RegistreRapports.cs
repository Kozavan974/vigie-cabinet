namespace Vigie.Core.Stockage;

public sealed class RegistreRapports
{
    public int Schema { get; set; } = 1;

    public List<EntreeRapport> Rapports { get; set; } = [];

    public static RegistreRapports Vide() => new();

    public bool EstValide() => Schema == 1 && Rapports is not null;
}

public sealed class EntreeRapport
{
    public string Identifiant { get; set; } = "";

    public string EmpreinteHtml { get; set; } = "";

    public string? EmpreintePdf { get; set; }

    public DateTimeOffset Heure { get; set; }

    public string Portee { get; set; } = "cePoste";

    public List<string> Formats { get; set; } = [];

    public bool Signe { get; set; }

    public string NomPoste { get; set; } = "";
}
