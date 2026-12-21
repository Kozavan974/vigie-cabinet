using System.Net;
using Vigie.Service.Installation;

namespace Vigie.Service.Tests.Installation;

public sealed class LecteurTailscaleTests
{
    [Fact]
    public void Chemin_program_files_autorise()
    {
        var exe = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Tailscale",
            "tailscale.exe");
        Assert.True(LecteurTailscaleWindows.CheminAutorise(exe));
    }

    [Fact]
    public void Chemin_utilisateur_refuse()
    {
        var exe = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Tailscale",
            "tailscale.exe");
        Assert.False(LecteurTailscaleWindows.CheminAutorise(exe));
    }

    [Fact]
    public void Extraire_adresses_tailscale_seulement()
    {
        const string json = """
            {
              "Peer": {
                "n1": { "TailscaleIPs": ["100.64.1.20", "192.168.1.10"] },
                "n2": { "TailscaleIPs": ["fd7a:115c:a1e0::1"] }
              }
            }
            """;
        var adresses = LecteurTailscaleWindows.ExtraireAdresses(json);
        Assert.Contains(IPAddress.Parse("100.64.1.20"), adresses);
        Assert.DoesNotContain(IPAddress.Parse("192.168.1.10"), adresses);
    }

    [Fact]
    public void Json_trop_grand_ignore()
    {
        var json = new string('x', 512_001);
        Assert.Empty(LecteurTailscaleWindows.ExtraireAdresses(json));
    }
}
