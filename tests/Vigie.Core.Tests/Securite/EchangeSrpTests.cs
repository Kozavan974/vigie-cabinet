using Vigie.Core.Securite;

namespace Vigie.Core.Tests.Securite;

public sealed class EchangeSrpTests
{
    [Fact]
    public void Echange_srp_complet_avec_bon_code()
    {
        const string code = "KQ-4821";
        var sel = EchangeSrp.GenererSel();
        var verificateur = EchangeSrp.GenererVerificateur(code, sel);

        var client = EchangeSrp.CreerClient(code);
        var serveur = EchangeSrp.CreerServeur(sel, verificateur);
        var m1 = EchangeSrp.CalculerM1Client(client, serveur.Sel, serveur.B);
        Assert.True(EchangeSrp.VerifierM1EtCalculerM2(serveur, client.A, m1, out var m2, out var cleServeur));
        Assert.True(EchangeSrp.VerifierM2(client, m1, m2));
        Assert.True(EchangeSrp.HmacEgaux(client.CleSession!, cleServeur));
    }

    [Fact]
    public void Faux_code_echoue()
    {
        var sel = EchangeSrp.GenererSel();
        var verificateur = EchangeSrp.GenererVerificateur("KQ-4821", sel);
        var client = EchangeSrp.CreerClient("ZZ-9999");
        var serveur = EchangeSrp.CreerServeur(sel, verificateur);
        var m1 = EchangeSrp.CalculerM1Client(client, serveur.Sel, serveur.B);
        Assert.False(EchangeSrp.VerifierM1EtCalculerM2(serveur, client.A, m1, out _, out _));
    }

    [Fact]
    public void Hmac_client_et_serveur_differents()
    {
        var cle = new byte[32];
        Random.Shared.NextBytes(cle);
        var liaison = new byte[32];
        var der1 = new byte[64];
        var der2 = new byte[64];
        Random.Shared.NextBytes(der1);
        Random.Shared.NextBytes(der2);
        var h1 = EchangeSrp.HmacClient(cle, liaison, der1, der2);
        var h2 = EchangeSrp.HmacServeur(cle, liaison, der1, der2);
        Assert.False(EchangeSrp.HmacEgaux(h1, h2));
    }
}
