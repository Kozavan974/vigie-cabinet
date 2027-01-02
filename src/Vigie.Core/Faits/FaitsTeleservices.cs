namespace Vigie.Core.Faits;

/// <summary>
/// Faits du groupe Téléservices. Aucun champ proxy ni PSC.
/// </summary>
public sealed class FaitsTeleservices
{
    public DateTimeOffset Maintenant { get; init; }

    public string Role { get; init; } = "posteCabinet";

    public bool TestsInternet { get; init; } = true;

    public bool CarteAbsente { get; init; }

    public bool PingOk { get; init; }

    public int EssaisPing { get; init; }

    public bool LecturePareFeuEchouee { get; init; }

    public bool PareFeuActif { get; init; }

    public bool SortieBloquee { get; init; }

    public int ProfilPareFeu { get; init; }

    public bool ServeurJoignable { get; init; }

    public string? RegionFuseau { get; init; }

    public bool ConfigXmlLue { get; init; }

    public string? NtpServer { get; init; }

    public string? NtpPortTexte { get; init; }

    public int NtpPort { get; init; } = AnalyseTeleservices.PortHeureDefaut;

    public bool PortHeureInvalide { get; init; }

    public bool SntpOk { get; init; }

    public string? DernierServeurHeureNtp { get; init; }

    public bool VersionAlmaproChangee { get; init; }

    public string? ServeurHeureConseille { get; init; }

    public string? VersionAlmaver { get; init; }

    public string? VersionMedicalProject { get; init; }

    public string? AlmaproMinForApCV { get; init; }
}

public interface ISourceFaitsTeleservices
{
    FaitsTeleservices Lire();

    FaitsTeleservices Lire(Cout cout);
}

public sealed class SourceFaitsTeleservicesFixe : ISourceFaitsTeleservices
{
    private readonly FaitsTeleservices _faits;

    public SourceFaitsTeleservicesFixe(FaitsTeleservices faits)
    {
        _faits = faits;
    }

    public FaitsTeleservices Lire() => _faits;

    public FaitsTeleservices Lire(Cout cout) => _faits;
}

public sealed class LecturePareFeuSortie
{
    public bool Echouee { get; init; }

    public bool PareFeuActif { get; init; }

    public int ActionSortie { get; init; } = 1;

    public int Profil { get; init; }

    public bool SortieBloquee =>
        !Echouee && AnalyseTeleservices.SortieBloqueeParPareFeu(PareFeuActif, ActionSortie);
}

public interface ISondePing
{
    bool Envoyer(System.Net.IPAddress adresse, TimeSpan delai);
}

public interface ISondeSntp
{
    bool Interroger(string hote, int port, TimeSpan delai);
}

public interface ISondePareFeuSortie
{
    LecturePareFeuSortie Lire();
}
