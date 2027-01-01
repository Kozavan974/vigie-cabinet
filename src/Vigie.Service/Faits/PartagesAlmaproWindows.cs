using Vigie.Core.Faits;
using Windows.Win32;
using Windows.Win32.Storage.FileSystem;

namespace Vigie.Service.Faits;

/// <summary>
/// Partages disque (hors partages spéciaux) et DACL du partage, lecture seule.
/// </summary>
public sealed class PartagesAlmaproWindows : ISondePartagesAlmaPro
{
    private const uint NerrSuccess = 0;
    private const uint ErrorMoreData = 234;
    private const uint StypeSpecial = 0x80000000;

    public LecturePartagesAlmaPro Lire()
    {
        var partages = new List<PartageFaits>();
        uint reprise = 0;
        uint statut;
        try
        {
            do
            {
                unsafe
                {
                    byte* tampon = null;
                    uint lus = 0;
                    uint total = 0;
                    statut = PInvoke.NetShareEnum(
                        default,
                        502,
                        &tampon,
                        PInvoke.MAX_PREFERRED_LENGTH,
                        &lus,
                        &total,
                        &reprise);
                    try
                    {
                        if (statut != NerrSuccess && statut != ErrorMoreData)
                        {
                            return new LecturePartagesAlmaPro { EnumerationEchouee = true };
                        }

                        if (tampon is null)
                        {
                            continue;
                        }

                        var entrees = (SHARE_INFO_502*)tampon;
                        for (var i = 0; i < lus; i++)
                        {
                            var typeBrut = (uint)entrees[i].shi502_type;
                            if ((typeBrut & StypeSpecial) != 0)
                            {
                                continue;
                            }

                            var type = entrees[i].shi502_type & SHARE_TYPE.STYPE_MASK;
                            if (type != SHARE_TYPE.STYPE_DISKTREE)
                            {
                                continue;
                            }

                            var nom = entrees[i].shi502_netname.ToString();
                            var chemin = entrees[i].shi502_path.ToString();
                            if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(chemin))
                            {
                                continue;
                            }

                            var sd = (nint)entrees[i].shi502_security_descriptor;
                            partages.Add(new PartageFaits
                            {
                                Nom = nom,
                                Chemin = chemin,
                                Special = false,
                                Droits = LecteurDaclWindows.DepuisDescripteur(
                                    sd,
                                    AnalyseAlmaPro.MasqueChangePartage),
                            });
                        }
                    }
                    finally
                    {
                        if (tampon is not null)
                        {
                            PInvoke.NetApiBufferFree(tampon);
                        }
                    }
                }
            }
            while (statut == ErrorMoreData);

            return new LecturePartagesAlmaPro { Partages = partages };
        }
        catch (Exception)
        {
            return new LecturePartagesAlmaPro { EnumerationEchouee = true };
        }
    }
}
