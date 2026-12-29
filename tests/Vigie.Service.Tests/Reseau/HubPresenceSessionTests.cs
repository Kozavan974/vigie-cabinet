using Vigie.Service.Reseau;

namespace Vigie.Service.Tests.Reseau;

public sealed class HubPresenceSessionTests
{
    [Fact]
    public void Presence_locale_serveur_suit_session_ouverte()
    {
        var session = new SessionInteractiveFixe(ouverte: true, nom: "Laurent");
        using var hub = new HubPresence(TimeProvider.System, "SERVEUR-LABO", "SERVEUR-LABO", session);

        var serveur = Assert.Single(hub.ListerPostes(), p => p.Role == "serveur");
        Assert.True(serveur.SessionOuverte);
        Assert.Equal("Laurent", serveur.NomSession);
    }

    [Fact]
    public void Presence_locale_serveur_sans_session_interactive()
    {
        var session = new SessionInteractiveFixe(ouverte: false, nom: null);
        using var hub = new HubPresence(TimeProvider.System, "SERVEUR-LABO", "SERVEUR-LABO", session);

        var serveur = Assert.Single(hub.ListerPostes(), p => p.Role == "serveur");
        Assert.False(serveur.SessionOuverte);
        Assert.Null(serveur.NomSession);
    }

    private sealed class SessionInteractiveFixe(bool ouverte, string? nom) : ILecteurSessionInteractive
    {
        public (bool Ouverte, string? Nom) Lire() => (ouverte, nom);
    }
}
