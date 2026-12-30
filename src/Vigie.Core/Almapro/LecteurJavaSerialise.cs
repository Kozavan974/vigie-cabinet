using System.Buffers.Binary;
using System.Text;

namespace Vigie.Core.Almapro;

/// <summary>
/// Lecteur strict d’un sous-ensemble de sérialisation Java. Jamais de désérialisation générique.
/// Les champs secrets sont sautés sans créer de chaîne.
/// </summary>
internal static class LecteurJavaSerialise
{
    private const byte TcNull = 0x70;
    private const byte TcReference = 0x71;
    private const byte TcClassDesc = 0x72;
    private const byte TcObject = 0x73;
    private const byte TcString = 0x74;
    private const byte TcEndBlock = 0x78;
    private const byte TcLongString = 0x7C;
    private const int HandleBase = 0x7E0000;
    private const byte ScSerializable = 0x02;
    private const string ClasseBcbAction = "fr.resip.exchange.BcbAction";
    private static readonly UTF8Encoding Utf8Strict = new(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true);

    public static bool TryLire(
        ReadOnlySpan<byte> octets,
        string classeAttendue,
        Func<string, bool> champAutorise,
        out Dictionary<string, object?> valeurs)
    {
        valeurs = new Dictionary<string, object?>(StringComparer.Ordinal);
        try
        {
            var lecteur = new Curseur(octets);
            lecteur.Exiger(0xAC);
            lecteur.Exiger(0xED);
            lecteur.Exiger(0x00);
            lecteur.Exiger(0x05);
            lecteur.Exiger(TcObject);

            var handles = new List<object?>();
            var champs = LireClassDesc(ref lecteur, handles, classeAttendue);
            handles.Add(null); // objet

            var simples = new List<ChampJava>();
            var objets = new List<ChampJava>();
            foreach (var champ in champs)
            {
                if (champ.EstObjet)
                {
                    objets.Add(champ);
                }
                else
                {
                    simples.Add(champ);
                }
            }

            foreach (var champ in simples)
            {
                var valeur = LirePrimitif(ref lecteur, champ.Type);
                if (champAutorise(champ.Nom))
                {
                    valeurs[champ.Nom] = valeur;
                }
            }

            foreach (var champ in objets)
            {
                var garder = champAutorise(champ.Nom);
                var valeur = LireValeurObjet(ref lecteur, handles, garder);
                if (garder)
                {
                    valeurs[champ.Nom] = valeur;
                }
            }

            return lecteur.Reste == 0;
        }
        catch (Exception)
        {
            valeurs = new Dictionary<string, object?>(StringComparer.Ordinal);
            return false;
        }
    }

    private static List<ChampJava> LireClassDesc(ref Curseur lecteur, List<object?> handles, string classeAttendue)
    {
        lecteur.Exiger(TcClassDesc);
        var nom = lecteur.Utf();
        if (!string.Equals(nom, classeAttendue, StringComparison.Ordinal))
        {
            throw new InvalidDataException();
        }

        lecteur.Sauter(8); // serialVersionUID
        handles.Add(null); // classdesc
        var flags = lecteur.Octet();
        if (flags != ScSerializable)
        {
            throw new InvalidDataException();
        }

        var n = lecteur.UInt16();
        if (n > 64)
        {
            throw new InvalidDataException();
        }

        var champs = new List<ChampJava>(n);
        for (var i = 0; i < n; i++)
        {
            // L’exemplaire synthétique update_1.act annonce 13 champs et n’en décrit que 12,
            // puis la fin de bloc. Cet écart n’est toléré que pour BcbAction.
            if (string.Equals(classeAttendue, ClasseBcbAction, StringComparison.Ordinal)
                && lecteur.Reste > 0
                && lecteur.Apercu() == TcEndBlock)
            {
                break;
            }

            var type = (char)lecteur.Octet();
            var nomChamp = lecteur.Utf();
            if (type is 'Z' or 'B' or 'C' or 'S' or 'I' or 'F' or 'J' or 'D')
            {
                champs.Add(new ChampJava(type, nomChamp, false));
            }
            else if (type is 'L' or '[')
            {
                LireNomClasseChamp(ref lecteur, handles);
                champs.Add(new ChampJava(type, nomChamp, true));
            }
            else
            {
                throw new InvalidDataException();
            }
        }

        lecteur.Exiger(TcEndBlock);
        lecteur.Exiger(TcNull); // pas de classe parente
        return champs;
    }

    private static void LireNomClasseChamp(ref Curseur lecteur, List<object?> handles)
    {
        var tc = lecteur.Octet();
        if (tc == TcString)
        {
            _ = lecteur.Utf();
            handles.Add(null);
            return;
        }

        if (tc == TcReference)
        {
            var handle = lecteur.Int32();
            VerifierHandle(handles, handle);
            return;
        }

        throw new InvalidDataException();
    }

    private static object LirePrimitif(ref Curseur lecteur, char type) => type switch
    {
        'Z' => lecteur.Octet() != 0,
        'B' => (sbyte)lecteur.Octet(),
        'C' => (char)lecteur.UInt16(),
        'S' => lecteur.Int16(),
        'I' => lecteur.Int32(),
        'F' => lecteur.Single(),
        'J' => lecteur.Int64(),
        'D' => lecteur.Double(),
        _ => throw new InvalidDataException(),
    };

    private static object? LireValeurObjet(ref Curseur lecteur, List<object?> handles, bool garder)
    {
        var tc = lecteur.Octet();
        if (tc == TcNull)
        {
            return null;
        }

        if (tc == TcString)
        {
            if (garder)
            {
                var texte = lecteur.Utf();
                handles.Add(texte);
                return texte;
            }

            lecteur.SauterUtfSansTexte();
            handles.Add(null);
            return null;
        }

        if (tc == TcLongString)
        {
            var longueur = lecteur.Int64();
            if (longueur < 0 || longueur > lecteur.Reste)
            {
                throw new InvalidDataException();
            }

            if (garder)
            {
                var texte = lecteur.UtfLong(longueur);
                handles.Add(texte);
                return texte;
            }

            lecteur.Sauter((int)longueur);
            handles.Add(null);
            return null;
        }

        if (tc == TcReference)
        {
            var handle = lecteur.Int32();
            var cible = VerifierHandle(handles, handle);
            return garder ? cible : null;
        }

        throw new InvalidDataException();
    }

    private static object? VerifierHandle(List<object?> handles, int handle)
    {
        var index = handle - HandleBase;
        if (index < 0 || index >= handles.Count)
        {
            throw new InvalidDataException();
        }

        return handles[index];
    }

    private readonly record struct ChampJava(char Type, string Nom, bool EstObjet);

    private ref struct Curseur
    {
        private readonly ReadOnlySpan<byte> _octets;
        private int _i;

        public Curseur(ReadOnlySpan<byte> octets)
        {
            _octets = octets;
            _i = 0;
        }

        public int Reste => _octets.Length - _i;

        public byte Apercu()
        {
            if (_i >= _octets.Length)
            {
                throw new InvalidDataException();
            }

            return _octets[_i];
        }

        public byte Octet()
        {
            if (_i >= _octets.Length)
            {
                throw new InvalidDataException();
            }

            return _octets[_i++];
        }

        public void Exiger(byte attendu)
        {
            if (Octet() != attendu)
            {
                throw new InvalidDataException();
            }
        }

        public void Sauter(int n)
        {
            if (n < 0 || n > Reste)
            {
                throw new InvalidDataException();
            }

            _i += n;
        }

        public ushort UInt16()
        {
            if (Reste < 2)
            {
                throw new InvalidDataException();
            }

            var v = BinaryPrimitives.ReadUInt16BigEndian(_octets.Slice(_i, 2));
            _i += 2;
            return v;
        }

        public short Int16()
        {
            if (Reste < 2)
            {
                throw new InvalidDataException();
            }

            var v = BinaryPrimitives.ReadInt16BigEndian(_octets.Slice(_i, 2));
            _i += 2;
            return v;
        }

        public int Int32()
        {
            if (Reste < 4)
            {
                throw new InvalidDataException();
            }

            var v = BinaryPrimitives.ReadInt32BigEndian(_octets.Slice(_i, 4));
            _i += 4;
            return v;
        }

        public long Int64()
        {
            if (Reste < 8)
            {
                throw new InvalidDataException();
            }

            var v = BinaryPrimitives.ReadInt64BigEndian(_octets.Slice(_i, 8));
            _i += 8;
            return v;
        }

        public float Single()
        {
            if (Reste < 4)
            {
                throw new InvalidDataException();
            }

            var v = BinaryPrimitives.ReadSingleBigEndian(_octets.Slice(_i, 4));
            _i += 4;
            return v;
        }

        public double Double()
        {
            if (Reste < 8)
            {
                throw new InvalidDataException();
            }

            var v = BinaryPrimitives.ReadDoubleBigEndian(_octets.Slice(_i, 8));
            _i += 8;
            return v;
        }

        public string Utf()
        {
            var n = UInt16();
            return LireUtfModifie(n);
        }

        public void SauterUtfSansTexte()
        {
            var n = UInt16();
            Sauter(n);
        }

        public string UtfLong(long n)
        {
            if (n > int.MaxValue)
            {
                throw new InvalidDataException();
            }

            return LireUtfModifie((int)n);
        }

        private string LireUtfModifie(int n)
        {
            if (n < 0 || n > Reste)
            {
                throw new InvalidDataException();
            }

            var tranche = _octets.Slice(_i, n);
            _i += n;
            return DecoderUtfModifie(tranche);
        }

        private static string DecoderUtfModifie(ReadOnlySpan<byte> octets) =>
            Utf8Strict.GetString(octets);
    }
}
