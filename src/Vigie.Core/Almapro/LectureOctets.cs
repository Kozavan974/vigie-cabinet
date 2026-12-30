namespace Vigie.Core.Almapro;

/// <summary>
/// Ouverture en lecture seule, partage complet, plafond lu sur le flux, fermeture immédiate.
/// </summary>
internal static class LectureOctets
{
    public const int TailleIni = 65_536;
    public const int TailleUninstall = 5_242_880;
    public const int TailleBinaireBcb = 4_096;
    public const int TaillePe = 4_096;

    public static LectureFichier<byte[]> Lire(string chemin, int limite, GardeCheminsAlmaPro garde)
    {
        ArgumentNullException.ThrowIfNull(garde);
        var refus = garde.Evaluer(chemin);
        if (refus is not null)
        {
            return LectureFichier<byte[]>.Refuse(refus.Value);
        }

        try
        {
            using var flux = new FileStream(
                chemin,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            var tampon = new byte[limite + 1];
            var lus = 0;
            while (lus < tampon.Length)
            {
                var n = flux.Read(tampon, lus, tampon.Length - lus);
                if (n == 0)
                {
                    break;
                }

                lus += n;
            }

            if (lus > limite)
            {
                return LectureFichier<byte[]>.Illisible(MotifLecture.TropGros);
            }

            if (lus != tampon.Length)
            {
                Array.Resize(ref tampon, lus);
            }

            return LectureFichier<byte[]>.Ok(tampon);
        }
        catch (FileNotFoundException)
        {
            return LectureFichier<byte[]>.Absent();
        }
        catch (DirectoryNotFoundException)
        {
            return LectureFichier<byte[]>.Absent();
        }
        catch (IOException ex) when (EstVerrou(ex))
        {
            return LectureFichier<byte[]>.Illisible(MotifLecture.Verrouille);
        }
        catch (Exception)
        {
            return LectureFichier<byte[]>.Illisible(MotifLecture.ErreurLecture);
        }
    }

    public static LectureFichier<DateTime> LireDateModification(string chemin, GardeCheminsAlmaPro garde)
    {
        ArgumentNullException.ThrowIfNull(garde);
        var refus = garde.Evaluer(chemin);
        if (refus is not null)
        {
            return LectureFichier<DateTime>.Refuse(refus.Value);
        }

        try
        {
            var info = new FileInfo(chemin);
            if (!info.Exists)
            {
                return LectureFichier<DateTime>.Absent();
            }

            return LectureFichier<DateTime>.Ok(info.LastWriteTime);
        }
        catch (FileNotFoundException)
        {
            return LectureFichier<DateTime>.Absent();
        }
        catch (DirectoryNotFoundException)
        {
            return LectureFichier<DateTime>.Absent();
        }
        catch (IOException ex) when (EstVerrou(ex))
        {
            return LectureFichier<DateTime>.Illisible(MotifLecture.Verrouille);
        }
        catch (Exception)
        {
            return LectureFichier<DateTime>.Illisible(MotifLecture.ErreurLecture);
        }
    }

    private static bool EstVerrou(IOException ex)
    {
        const int violationPartage = unchecked((int)0x80070020);
        const int verrouViolation = unchecked((int)0x80070021);
        return ex.HResult is violationPartage or verrouViolation;
    }
}
