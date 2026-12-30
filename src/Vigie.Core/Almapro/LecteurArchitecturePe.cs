namespace Vigie.Core.Almapro;

/// <summary>
/// Architecture d’un fichier PE, lue sur les 4 096 premiers octets seulement.
/// </summary>
public static class LecteurArchitecturePe
{
    public static LectureFichier<ArchitecturePe> Lire(string chemin, GardeCheminsAlmaPro? garde = null)
    {
        garde ??= new GardeCheminsAlmaPro();
        var octets = LectureOctets.Lire(chemin, LectureOctets.TaillePe, garde);
        if (octets.Statut != StatutLecture.Lu || octets.Valeur is null)
        {
            return octets.Statut switch
            {
                StatutLecture.Absent => LectureFichier<ArchitecturePe>.Absent(),
                StatutLecture.Refuse => LectureFichier<ArchitecturePe>.Refuse(octets.Motif ?? MotifLecture.CheminInterdit),
                _ => LectureFichier<ArchitecturePe>.Illisible(octets.Motif ?? MotifLecture.ErreurLecture),
            };
        }

        return LectureFichier<ArchitecturePe>.Ok(Analyser(octets.Valeur));
    }

    public static ArchitecturePe Analyser(ReadOnlySpan<byte> octets)
    {
        if (octets.Length < 64 || octets[0] != (byte)'M' || octets[1] != (byte)'Z')
        {
            return ArchitecturePe.Absente;
        }

        var lfanew = BitConverter.ToInt32(octets.Slice(0x3C, 4));
        if (lfanew < 0 || lfanew + 6 > octets.Length)
        {
            return ArchitecturePe.Absente;
        }

        if (octets[lfanew] != (byte)'P'
            || octets[lfanew + 1] != (byte)'E'
            || octets[lfanew + 2] != 0
            || octets[lfanew + 3] != 0)
        {
            return ArchitecturePe.Absente;
        }

        var machine = BitConverter.ToUInt16(octets.Slice(lfanew + 4, 2));
        return machine switch
        {
            0x014C => ArchitecturePe.Bits32,
            0x8664 or 0xAA64 => ArchitecturePe.Bits64,
            _ => ArchitecturePe.Absente,
        };
    }
}
