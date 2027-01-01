using Vigie.Core.Faits;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace Vigie.Service.Faits;

public sealed class EspaceVolumeWindows : IEspaceVolume
{
    public long? LibreOctets(string chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin))
        {
            return null;
        }

        try
        {
            var dossier = Directory.Exists(chemin) ? chemin : Path.GetDirectoryName(chemin);
            if (string.IsNullOrWhiteSpace(dossier))
            {
                return null;
            }

            if (CheminsFaits.EstUnc(dossier) && !dossier.EndsWith('\\'))
            {
                dossier += "\\";
            }

            if (!PInvoke.GetDiskFreeSpaceEx(dossier, out ulong libreAppelant, out _, out _))
            {
                return null;
            }

            return (long)libreAppelant;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
