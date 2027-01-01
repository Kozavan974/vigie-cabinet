using System.Net;

namespace Vigie.Core.Faits;

public sealed class LectureCarteReseau
{
    public bool Trouvee { get; init; }

    public bool Connectee { get; init; }

    public uint IfIndex { get; init; }

    public Guid Adaptateur { get; init; }

    public bool Tailscale { get; init; }
}

public sealed class LectureProfilConnexion
{
    public bool Trouve { get; init; }

    public int? NetworkCategory { get; init; }
}

public sealed class LectureGroupesPareFeu
{
    public bool Echouee { get; init; }

    public bool DecouverteActive { get; init; }

    public bool PartageActif { get; init; }

    public string IdentifiantDecouverte { get; init; } = AnalyseReseau.GroupeDecouverte;

    public string IdentifiantPartage { get; init; } = AnalyseReseau.GroupePartageFichiers;
}

public sealed class LectureServicesDecouverte
{
    public bool AccesScmEchoue { get; init; }

    public bool FdResPubPresent { get; init; }

    public bool FdResPubDemarre { get; init; }

    public bool SsdpSrvPresent { get; init; }

    public bool SsdpSrvDemarre { get; init; }
}

public sealed class LectureSondeTcp
{
    public bool NomIntrouvable { get; init; }

    public bool Reussi { get; init; }
}

public sealed class LectureVirtualisation
{
    public bool ProcessusTrouve { get; init; }

    public bool Autorisee { get; init; }

    public bool Active { get; init; }
}

public sealed class LectureSessionNet08
{
    public bool Repondu { get; init; }

    public bool CheminReseauVide { get; init; }

    public bool CheminMedAbsent { get; init; }

    public bool AccesCheminReseauOk { get; init; }

    public bool AccesCheminMedOk { get; init; }

    public string? CodeErreurCheminReseau { get; init; }

    public string? CodeErreurCheminMed { get; init; }
}

public sealed class LectureSessionNet09
{
    public bool Repondu { get; init; }

    public bool CopiePresente { get; init; }

    public string? ServerName { get; init; }

    public string? CheminReseau { get; init; }

    public string? Version { get; init; }
}

public interface ISondeCarteReseau
{
    LectureCarteReseau LireRouteParDefaut();

    LectureCarteReseau LireRouteVers(IPAddress destination);

    LectureCarteReseau LireCarteTailscale();
}

public interface ISondeProfilConnexion
{
    LectureProfilConnexion Lire(uint ifIndex);
}

public interface ISondeGroupesPareFeu
{
    LectureGroupesPareFeu Lire(int masqueProfil);
}

public interface ISondeServicesDecouverte
{
    LectureServicesDecouverte Lire();
}

public interface ISondeTcp
{
    LectureSondeTcp Sonder(string hote, int port);
}

public interface ISondePresenceVigie
{
    bool ServeurJoignable { get; }
}

public interface ISondeVirtualisationAlmaPro
{
    LectureVirtualisation Lire();
}

public interface ISondeSessionControle
{
    LectureSessionNet08 LireNet08();

    LectureSessionNet09 LireNet09();
}

public sealed class PresenceVigieFixe : ISondePresenceVigie
{
    public PresenceVigieFixe(bool joignable) => ServeurJoignable = joignable;

    public bool ServeurJoignable { get; }
}
