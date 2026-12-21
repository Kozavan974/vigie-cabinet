namespace Vigie.Core.Protocole;

public enum IssueVersionProtocole
{
    Acceptee,
    Precedente,
    TropAncienne,
}

public static class ValidationVersion
{
    public static IssueVersionProtocole Evaluer(int versionClient, int versionServeur = LimitesProtocole.VersionCourante)
    {
        if (versionClient == versionServeur)
        {
            return IssueVersionProtocole.Acceptee;
        }

        if (versionClient == versionServeur - 1)
        {
            return IssueVersionProtocole.Precedente;
        }

        return IssueVersionProtocole.TropAncienne;
    }

    public static bool AccepteEchangesNormaux(int versionClient, int versionServeur = LimitesProtocole.VersionCourante) =>
        Evaluer(versionClient, versionServeur) is IssueVersionProtocole.Acceptee or IssueVersionProtocole.Precedente;
}
