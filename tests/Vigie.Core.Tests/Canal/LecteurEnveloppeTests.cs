using System.Text;
using System.Text.Json;
using Vigie.Core.Canal;

namespace Vigie.Core.Tests.Canal;

public sealed class LecteurEnveloppeTests
{
    [Fact]
    public void Enveloppe_nominale_est_lue()
    {
        var id = Guid.NewGuid().ToString("D");
        var json = "{\"v\":1,\"type\":\"etat.lire\",\"id\":\"" + id + "\",\"reponseA\":null,\"donnees\":{}}";
        var issue = LecteurEnveloppe.Lire(json, out var enveloppe);

        Assert.Equal(IssueLectureCanal.Ok, issue);
        Assert.NotNull(enveloppe);
        Assert.Equal("etat.lire", enveloppe.Type);
        Assert.Equal(id, enveloppe.Id);
        Assert.Null(enveloppe.ReponseA);
    }

    [Fact]
    public void Champ_inconnu_est_ignore()
    {
        var id = Guid.NewGuid().ToString("D");
        var json = "{\"v\":1,\"type\":\"etat.lire\",\"id\":\"" + id + "\",\"reponseA\":null,\"donnees\":{},\"extra\":true}";
        var issue = LecteurEnveloppe.Lire(json, out var enveloppe);

        Assert.Equal(IssueLectureCanal.Ok, issue);
        Assert.NotNull(enveloppe);
        Assert.Equal("etat.lire", enveloppe.Type);
    }

    [Fact]
    public void Json_illisible_est_mal_forme()
    {
        var issue = LecteurEnveloppe.Lire("{", out var enveloppe);
        Assert.Equal(IssueLectureCanal.MalForme, issue);
        Assert.Null(enveloppe);
    }

    [Fact]
    public void Utf8_invalide_est_mal_forme()
    {
        var issue = LecteurEnveloppe.Lire(new byte[] { 0xFF, 0xFE, 0xFD }, out var enveloppe);
        Assert.Equal(IssueLectureCanal.MalForme, issue);
        Assert.Null(enveloppe);
    }

    [Fact]
    public void Message_plus_long_que_le_plafond_est_trop_long()
    {
        var trop = new byte[LimitesCanal.TailleMaxMessage + 1];
        Array.Fill(trop, (byte)'a');
        var issue = LecteurEnveloppe.Lire(trop, out var enveloppe);
        Assert.Equal(IssueLectureCanal.TropLong, issue);
        Assert.Null(enveloppe);
    }

    [Fact]
    public void Identifiant_hors_format_est_mal_forme()
    {
        var json = "{\"v\":1,\"type\":\"etat.lire\",\"id\":\"pas-un-uuid\",\"reponseA\":null,\"donnees\":{}}";
        var issue = LecteurEnveloppe.Lire(json, out var enveloppe);
        Assert.Equal(IssueLectureCanal.MalForme, issue);
        Assert.Null(enveloppe);
    }

    [Fact]
    public void Reponse_porte_reponseA()
    {
        var demande = EnveloppeCanal.Demande("etat.lire", JsonSerializer.SerializeToElement(new Dictionary<string, object?>()));
        var reponse = EnveloppeCanal.Reponse("etat.lire.reponse", demande.Id, JsonSerializer.SerializeToElement(new Dictionary<string, object?> { ["ok"] = true }));
        var octets = LecteurEnveloppe.Ecrire(reponse);
        var issue = LecteurEnveloppe.Lire(octets, out var lue);

        Assert.Equal(IssueLectureCanal.Ok, issue);
        Assert.NotNull(lue);
        Assert.Equal(demande.Id, lue.ReponseA);
        Assert.Equal("etat.lire.reponse", lue.Type);
    }

    [Fact]
    public void Plafond_est_65536_octets()
    {
        Assert.Equal(65_536, LimitesCanal.TailleMaxMessage);
        Assert.Equal("Vigie", LimitesCanal.NomProduction);
        Assert.Equal(TimeSpan.FromSeconds(2), LimitesCanal.DelaiReconnexionInitial);
        Assert.Equal(TimeSpan.FromMinutes(5), LimitesCanal.DelaiReconnexionPlafond);
    }

    [Fact]
    public void Ecriture_utf8_reste_sous_le_plafond()
    {
        var demande = EnveloppeCanal.Demande("etat.lire", JsonSerializer.SerializeToElement(new Dictionary<string, object?>()));
        var octets = LecteurEnveloppe.Ecrire(demande);
        Assert.True(octets.Length <= LimitesCanal.TailleMaxMessage);
        Assert.Equal(octets.Length, Encoding.UTF8.GetByteCount(Encoding.UTF8.GetString(octets)));
    }
}
