using System.Runtime.InteropServices;
using Vigie.Core.Faits;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Storage.FileSystem;
using Windows.Win32.System.Ioctl;

namespace Vigie.Service.Faits;

/// <summary>
/// Numéros de disque physique d’un volume : GetVolumePathName,
/// GetVolumeNameForVolumeMountPoint, CreateFile (accès 0, partage lecture/écriture,
/// OPEN_EXISTING), IOCTL_VOLUME_GET_VOLUME_DISK_EXTENTS. ERROR_MORE_DATA : nouvel essai.
/// </summary>
public sealed class DisquePhysiqueWindows : IDisquePhysique
{
    private const int ErrorMoreData = 234;

    public IReadOnlyList<int>? Numeros(string chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin) || CheminsFaits.EstUnc(chemin))
        {
            return null;
        }

        try
        {
            var volumePath = new char[261];
            unsafe
            {
                fixed (char* pChemin = chemin)
                fixed (char* pVolume = volumePath)
                {
                    if (!PInvoke.GetVolumePathName(pChemin, pVolume, (uint)volumePath.Length))
                    {
                        return null;
                    }
                }
            }

            var montage = new string(volumePath).TrimEnd('\0');
            if (string.IsNullOrWhiteSpace(montage))
            {
                return null;
            }

            if (!montage.EndsWith('\\'))
            {
                montage += "\\";
            }

            var nomVolume = new char[64];
            unsafe
            {
                fixed (char* pMontage = montage)
                fixed (char* pNom = nomVolume)
                {
                    if (!PInvoke.GetVolumeNameForVolumeMountPoint(pMontage, pNom, (uint)nomVolume.Length))
                    {
                        return null;
                    }
                }
            }

            var guid = new string(nomVolume).TrimEnd('\0').TrimEnd('\\');
            using var handle = PInvoke.CreateFile(
                guid,
                0,
                FILE_SHARE_MODE.FILE_SHARE_READ | FILE_SHARE_MODE.FILE_SHARE_WRITE,
                null,
                FILE_CREATION_DISPOSITION.OPEN_EXISTING,
                FILE_FLAGS_AND_ATTRIBUTES.FILE_ATTRIBUTE_NORMAL,
                null);

            if (handle.IsInvalid)
            {
                return null;
            }

            return LireExtents(handle);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static IReadOnlyList<int>? LireExtents(SafeHandle handle)
    {
        var taille = Marshal.SizeOf<VOLUME_DISK_EXTENTS>();
        for (var essai = 0; essai < 4; essai++)
        {
            var buffer = Marshal.AllocHGlobal(taille);
            try
            {
                uint rendus = 0;
                unsafe
                {
                    var ok = PInvoke.DeviceIoControl(
                        new HANDLE(handle.DangerousGetHandle()),
                        PInvoke.IOCTL_VOLUME_GET_VOLUME_DISK_EXTENTS,
                        null,
                        0,
                        buffer.ToPointer(),
                        (uint)taille,
                        &rendus,
                        null);
                    var erreur = Marshal.GetLastWin32Error();
                    var extents = Marshal.PtrToStructure<VOLUME_DISK_EXTENTS>(buffer);
                    var n = (int)extents.NumberOfDiskExtents;
                    if (!ok && erreur == ErrorMoreData && n > 1)
                    {
                        taille = Marshal.SizeOf<VOLUME_DISK_EXTENTS>()
                            + ((n - 1) * Marshal.SizeOf<DISK_EXTENT>());
                        continue;
                    }

                    if (!ok && n <= 0)
                    {
                        return null;
                    }

                    if (n <= 0)
                    {
                        return null;
                    }

                    var numeros = new HashSet<int>();
                    var premier = buffer + Marshal.OffsetOf<VOLUME_DISK_EXTENTS>(nameof(VOLUME_DISK_EXTENTS.Extents)).ToInt32();
                    var tailleExtent = Marshal.SizeOf<DISK_EXTENT>();
                    for (var i = 0; i < n; i++)
                    {
                        var extent = Marshal.PtrToStructure<DISK_EXTENT>(premier + (i * tailleExtent));
                        numeros.Add((int)extent.DiskNumber);
                    }

                    return [.. numeros];
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        return null;
    }
}
