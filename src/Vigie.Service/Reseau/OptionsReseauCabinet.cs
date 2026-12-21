using Vigie.Core.Protocole;
using Vigie.Core.Securite;
using Vigie.Core.Stockage;

namespace Vigie.Service.Reseau;

public sealed class OptionsReseauCabinet
{
    public required MagasinVigie Magasin { get; init; }

    public required AutoriteCabinet Autorite { get; init; }

    public required FenetreAppairageService Fenetre { get; init; }

    public required IGestionnairePareFeu PareFeu { get; init; }

    public required IMagasinClesEcdsa MagasinCles { get; init; }

    public int PortTcp { get; init; } = LimitesProtocole.PortTcp;

    public int PortUdp { get; init; } = LimitesProtocole.PortUdp;

    /// <summary>Injectable pour simuler un serveur en avance (tests N-2).</summary>
    public int VersionServeur { get; init; } = LimitesProtocole.VersionCourante;

    public TimeProvider Horloge { get; init; } = TimeProvider.System;

    public HubPresence? Hub { get; init; }

    public Action<string>? Noter { get; init; }
}
