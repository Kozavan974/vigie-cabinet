namespace Vigie.Service.Installation;

/// <summary>
/// Signalement au serveur (meilleur effort). Production J1.7a : tentative locale seulement.
/// </summary>
public sealed class NotifierDesinstallation : INotifierDesinstallation
{
    public bool DernierSignalement { get; private set; }

    public void SignalerAuServeurSiJoignable()
    {
        DernierSignalement = true;
    }
}
