using Vigie.Core.Faits;

namespace Vigie.Core.Tests.Almapro;

public sealed class AnalyseAlmaProTests
{
    [Theory]
    [InlineData(@"--defaults-file=C:\mysql\my.ini", @"C:\mysql\my.ini")]
    [InlineData(@"--defaults-file=""C:\Program Files\MySQL\my.ini""", @"C:\Program Files\MySQL\my.ini")]
    [InlineData(@"--defaults-file C:\mysql\my.ini --standalone", @"C:\mysql\my.ini")]
    public void Defaults_file_avec_ou_sans_guillemets(string ligne, string attendu)
    {
        Assert.Equal(attendu, AnalyseAlmaPro.ExtraireDefaultsFile(ligne));
    }

    [Fact]
    public void Remote_addresses_cidr_et_plage()
    {
        Assert.True(AnalyseAlmaPro.AdressesCouvrentSousReseau("192.168.1.0/24", "192.168.1.10", 24));
        Assert.True(AnalyseAlmaPro.AdressesCouvrentSousReseau("192.168.1.0-192.168.1.255", "192.168.1.10", 24));
        Assert.True(AnalyseAlmaPro.AdressesCouvrentSousReseau("LocalSubnet", "192.168.1.10", 24));
        Assert.True(AnalyseAlmaPro.AdressesCouvrentSousReseau("LocalSubnet4", "192.168.1.10", 24));
        Assert.False(AnalyseAlmaPro.AdressesCouvrentSousReseau("10.0.0.0/24", "192.168.1.10", 24));
    }

    [Fact]
    public void Programme_mysqld_avec_ports_etoile()
    {
        var regle = new ReglePareFeuFaits
        {
            Active = true,
            Direction = AnalyseAlmaPro.DirectionEntree,
            Action = AnalyseAlmaPro.ActionAutoriser,
            Protocole = AnalyseAlmaPro.ProtocoleTcp,
            PortsLocaux = "*",
            AdressesDistantes = "*",
            Programme = @"%ProgramFiles%\MySQL\MySQL Server 5.0\bin\mysqld-nt.exe",
            Profils = 2,
        };
        Assert.True(AnalyseAlmaPro.RegleAutoriseMysql(regle, 3306, 2, "192.168.1.10", 24));
    }

    [Fact]
    public void Defender_prefixe_file_sous_almapro()
    {
        Assert.True(AnalyseAlmaPro.RessourceSousDossier(@"file:_C:\almapro\AlmaProV4.exe", @"C:\almapro"));
        Assert.True(AnalyseAlmaPro.RessourceSousDossier(@"containerfile:_C:\almapro\AlmaProV4.exe", @"C:\almapro"));
        Assert.False(AnalyseAlmaPro.RessourceSousDossier(@"file:_C:\almapro2\x.exe", @"C:\almapro"));
    }

    [Fact]
    public void Deny_tout_le_monde_bloque_aussi_utilisateurs()
    {
        AnalyseAlmaPro.EvaluerDacl(
            [
                new AceFaits
                {
                    Sid = AnalyseAlmaPro.SidToutLeMonde,
                    Masque = AnalyseAlmaPro.MasqueModifierNtfs,
                    Refuse = true,
                },
            ],
            AnalyseAlmaPro.MasqueModifierNtfs,
            out _,
            out _,
            out var denyEveryone,
            out var denyUsers);
        Assert.True(denyEveryone);
        Assert.True(denyUsers);
    }

    [Fact]
    public void Inherit_only_ignoree()
    {
        AnalyseAlmaPro.EvaluerDacl(
            [
                new AceFaits
                {
                    Sid = AnalyseAlmaPro.SidToutLeMonde,
                    Masque = AnalyseAlmaPro.MasqueModifierNtfs,
                    Refuse = true,
                    InheritOnly = true,
                },
                new AceFaits
                {
                    Sid = AnalyseAlmaPro.SidToutLeMonde,
                    Masque = AnalyseAlmaPro.MasqueModifierNtfs,
                    Refuse = false,
                },
            ],
            AnalyseAlmaPro.MasqueModifierNtfs,
            out var allowEveryone,
            out _,
            out var denyEveryone,
            out _);
        Assert.True(allowEveryone);
        Assert.False(denyEveryone);
    }

    [Fact]
    public void Famille_windev_ignore_wd250()
    {
        Assert.True(AnalyseAlmaPro.EstWdVm("wd300vm.dll", out var famille));
        Assert.Equal(300, famille);
        Assert.False(AnalyseAlmaPro.EstWdVm("wd250vm.dll", out _));
        Assert.True(AnalyseAlmaPro.EstFamilleWinDev("wd300sql.dll", 300));
        Assert.False(AnalyseAlmaPro.EstFamilleWinDev("wd250sql.dll", 300));
    }
}
