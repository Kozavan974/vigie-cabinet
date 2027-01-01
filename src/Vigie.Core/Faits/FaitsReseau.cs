namespace Vigie.Core.Faits;

public sealed class FaitsReseau
{
    public string Role { get; init; } = "posteCabinet";

    public bool HorsDuCabinet { get; init; }

    public bool SessionOuverte { get; init; }

    public bool CarteAbsente { get; init; }

    public bool CarteTailscaleAbsente { get; init; }

    public int? CategorieReseau { get; init; }

    public int MasquePareFeu { get; init; }

    public bool LecturePareFeuEchouee { get; init; }

    public bool GroupeDecouverteActif { get; init; }

    public bool GroupePartageActif { get; init; }

    public string IdentifiantGroupeDecouverte { get; init; } = AnalyseReseau.GroupeDecouverte;

    public string IdentifiantGroupePartage { get; init; } = AnalyseReseau.GroupePartageFichiers;

    public bool AccesScmEchoue { get; init; }

    public bool FdResPubDemarre { get; init; }

    public bool FdResPubPresent { get; init; }

    public bool SsdpSrvDemarre { get; init; }

    public bool SsdpSrvPresent { get; init; }

    public bool ServeurJoignable { get; init; }

    public bool NomServeurIntrouvable { get; init; }

    public bool TcpMysqlOk { get; init; }

    public bool TcpSmbOk { get; init; }

    public int PortMysql { get; init; } = AnalyseAlmaPro.PortMysqlDefaut;

    public bool PortMysqlRecu { get; init; }

    public bool EchecTotalNet06 { get; init; }

    public bool FenetreNet06Atteinte { get; init; }

    public string? AdresseServeur { get; init; }

    public string? ServerName { get; init; }

    public bool ServerNameAbsentOuLocal { get; init; }

    public bool AdresseServeurInconnue { get; init; }

    public bool AdresseDifferente { get; init; }

    public bool CopieProfilLue { get; init; }

    public bool CopieProfilDifferente { get; init; }

    public bool VirtualisationActive { get; init; }

    public bool? VirtualisationObservee { get; init; }

    public bool CheminReseauVide { get; init; }

    public bool CheminMedAbsent { get; init; }

    public bool AccesCheminReseauOk { get; init; }

    public bool AccesCheminMedOk { get; init; }

    public string? CodeErreurCheminReseau { get; init; }

    public string? CodeErreurCheminMed { get; init; }

    public bool SessionSansReponse { get; init; }
}

public interface ISourceFaitsReseau
{
    FaitsReseau Lire();

    FaitsReseau Lire(Cout cout);
}

public sealed class SourceFaitsReseauFixe : ISourceFaitsReseau
{
    private readonly FaitsReseau _faits;

    public SourceFaitsReseauFixe(FaitsReseau faits)
    {
        _faits = faits;
    }

    public FaitsReseau Lire() => _faits;

    public FaitsReseau Lire(Cout cout) => _faits;
}
