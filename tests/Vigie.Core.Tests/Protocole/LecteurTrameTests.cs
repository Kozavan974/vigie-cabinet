using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using Vigie.Core.Canal;
using Vigie.Core.Protocole;

namespace Vigie.Core.Tests.Protocole;

public sealed class LecteurTrameTests
{
    [Fact]
    public void Trame_valide_est_lue()
    {
        var message = EnveloppeCanal.Demande(
            TypesProtocole.Ouverture,
            JsonSerializer.SerializeToElement(new Dictionary<string, object?>()));
        var trame = LecteurTrame.Ecrire(message);

        Assert.True(LecteurTrame.EssayerLireLongueur(trame.AsSpan(0, 4), out var longueur));
        Assert.Equal(trame.Length - 4, longueur);
        Assert.Equal(IssueLectureTrame.Ok, LecteurTrame.LireJson(trame.AsSpan(4), out var lu));
        Assert.NotNull(lu);
        Assert.Equal(TypesProtocole.Ouverture, lu.Type);
    }

    [Fact]
    public void Json_trop_long_est_refuse()
    {
        var trop = new byte[LimitesProtocole.TailleMaxJson + 1];
        Array.Fill(trop, (byte)'a');
        Assert.Equal(IssueLectureTrame.TropLong, LecteurTrame.LireJson(trop, out _));
    }

    [Fact]
    public void Champ_obligatoire_manquant_est_mal_forme()
    {
        var json = Encoding.UTF8.GetBytes("""{"v":1,"type":"ouverture","id":"not-a-uuid","reponseA":null,"donnees":{}}""");
        Assert.Equal(IssueLectureTrame.MalForme, LecteurTrame.LireJson(json, out _));
    }

    [Fact]
    public void Prefixe_longueur_gros_boutiste()
    {
        Span<byte> prefixe = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(prefixe, 42);
        Assert.True(LecteurTrame.EssayerLireLongueur(prefixe, out var n));
        Assert.Equal(42, n);
    }
}
