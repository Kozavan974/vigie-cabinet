using System.Net;
using System.Net.Sockets;
using Vigie.Core.Almapro;
using Vigie.Core.Protocole;
using Vigie.Core.Role;

namespace Vigie.Service.Installation;

/// <summary>
/// Découverte UDP 47852 puis sonde TCP 47851. LAN ou Tailscale selon l’adresse.
/// </summary>
public sealed class SondeServeurVigieWindows : ISondeServeurVigie
{
    private readonly int _portTcp;
    private readonly int _portUdp;
    private readonly LecteurTailscaleWindows _tailscale;
    private readonly TimeSpan _delai;

    public SondeServeurVigieWindows(
        LecteurTailscaleWindows? tailscale = null,
        int portTcp = 0,
        int portUdp = 0,
        TimeSpan? delai = null)
    {
        _tailscale = tailscale ?? new LecteurTailscaleWindows();
        _portTcp = portTcp == 0 ? LimitesProtocole.PortTcp : portTcp;
        _portUdp = portUdp == 0 ? LimitesProtocole.PortUdp : portUdp;
        _delai = delai ?? TimeSpan.FromSeconds(2);
    }

    public string? DerniereAdresse { get; private set; }

    public string? DernierNomWindows { get; private set; }

    public CheminServeurVigie Sonder()
    {
        DerniereAdresse = null;
        DernierNomWindows = null;

        var lan = DecouvrirLan();
        if (lan is not null && TcpJoignable(lan.Value.Adresse))
        {
            DerniereAdresse = lan.Value.Adresse.ToString();
            DernierNomWindows = lan.Value.Nom;
            return AdressesReseau.EstTailscale(lan.Value.Adresse)
                ? CheminServeurVigie.Tailscale
                : CheminServeurVigie.Lan;
        }

        foreach (var adresse in _tailscale.ListerAdressesPairs())
        {
            if (TcpJoignable(adresse))
            {
                DerniereAdresse = adresse.ToString();
                return CheminServeurVigie.Tailscale;
            }
        }

        return CheminServeurVigie.Injoignable;
    }

    public bool TcpJoignable(IPAddress adresse)
    {
        try
        {
            using var tcp = new TcpClient();
            var tache = tcp.ConnectAsync(adresse, _portTcp);
            return tache.Wait(_delai) && tcp.Connected;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public bool TcpJoignable(string hote)
    {
        if (IPAddress.TryParse(hote, out var ip))
        {
            return TcpJoignable(ip);
        }

        try
        {
            using var tcp = new TcpClient();
            var tache = tcp.ConnectAsync(hote, _portTcp);
            return tache.Wait(_delai) && tcp.Connected;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private (IPAddress Adresse, string? Nom)? DecouvrirLan()
    {
        try
        {
            using var udp = new UdpClient();
            udp.EnableBroadcast = true;
            udp.Client.ReceiveTimeout = (int)_delai.TotalMilliseconds;
            var demande = DecouverteUdp.CreerDemande();
            udp.Send(demande, demande.Length, new IPEndPoint(IPAddress.Broadcast, _portUdp));
            var distant = new IPEndPoint(IPAddress.Any, 0);
            var reponse = udp.Receive(ref distant);
            if (!DecouverteUdp.EssayerLireReponse(reponse, out var nom, out _))
            {
                return null;
            }

            return (distant.Address, nom);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
