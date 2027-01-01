using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Vigie.Core.Almapro;

namespace Vigie.Checks.Tests.Sauvegarde;

public sealed class SavDemarrageEtMetadonneesTests
{
    [Fact]
    public void ListerMetadonnees_profondeur_1_et_ignore_lien()
    {
        var racine = Path.Combine(Path.GetTempPath(), "Vigie-svg-" + Guid.NewGuid().ToString("N"));
        var cible = Path.Combine(Path.GetTempPath(), "Vigie-svg-cible-" + Guid.NewGuid().ToString("N"));
        var lien = Path.Combine(racine, "lien");
        Directory.CreateDirectory(racine);
        try
        {
            File.WriteAllText(Path.Combine(racine, "a.bin"), "a");
            var sous = Path.Combine(racine, "ARCHIVE1");
            Directory.CreateDirectory(sous);
            File.WriteAllText(Path.Combine(sous, "b.bin"), "bb");
            var profond = Path.Combine(sous, "trop");
            Directory.CreateDirectory(profond);
            File.WriteAllText(Path.Combine(profond, "c.bin"), "ccc");

            Directory.CreateDirectory(cible);
            File.WriteAllText(Path.Combine(cible, "secret.bin"), "xxxx");
            Assert.True(CreerJonction(lien, cible), "La jonction de test n'a pas pu être créée.");
            Assert.True((File.GetAttributes(lien) & FileAttributes.ReparsePoint) != 0);

            var lecture = new LecteurFichiersAlmaPro().ListerMetadonneesSauvegarde(racine);
            Assert.True(lecture.EstLu);
            var noms = lecture.Valeur!.Fichiers.Select(f => f.Nom).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Assert.Contains("a.bin", noms);
            Assert.Contains("b.bin", noms);
            Assert.DoesNotContain("c.bin", noms);
            Assert.DoesNotContain("secret.bin", noms);
        }
        finally
        {
            try
            {
                if (Directory.Exists(lien))
                {
                    Directory.Delete(lien);
                }
            }
            catch (Exception)
            {
            }

            try
            {
                Directory.Delete(racine, recursive: true);
            }
            catch (Exception)
            {
            }

            try
            {
                Directory.Delete(cible, recursive: true);
            }
            catch (Exception)
            {
            }
        }
    }

    private static bool CreerJonction(string jonction, string cible)
    {
        Directory.CreateDirectory(jonction);
        var substitut = @"\??\" + Path.GetFullPath(cible);
        var nomAffiche = Path.GetFullPath(cible);
        var substitutOctets = Encoding.Unicode.GetBytes(substitut);
        var afficheOctets = Encoding.Unicode.GetBytes(nomAffiche);
        var pathBuffer = substitutOctets.Length + 2 + afficheOctets.Length + 2;
        var dataLength = (ushort)(8 + pathBuffer);
        var total = 8 + dataLength;
        var buffer = new byte[total];
        BitConverter.TryWriteBytes(buffer.AsSpan(0, 4), 0xA0000003u);
        BitConverter.TryWriteBytes(buffer.AsSpan(4, 2), dataLength);
        BitConverter.TryWriteBytes(buffer.AsSpan(8, 2), (ushort)0);
        BitConverter.TryWriteBytes(buffer.AsSpan(10, 2), (ushort)substitutOctets.Length);
        BitConverter.TryWriteBytes(buffer.AsSpan(12, 2), (ushort)(substitutOctets.Length + 2));
        BitConverter.TryWriteBytes(buffer.AsSpan(14, 2), (ushort)afficheOctets.Length);
        substitutOctets.CopyTo(buffer.AsSpan(16));
        afficheOctets.CopyTo(buffer.AsSpan(16 + substitutOctets.Length + 2));

        using var handle = CreateFile(
            jonction,
            0x40000000,
            0,
            IntPtr.Zero,
            3,
            0x02000000 | 0x00200000,
            IntPtr.Zero);
        if (handle.IsInvalid)
        {
            return false;
        }

        return DeviceIoControl(
            handle,
            0x000900A4,
            buffer,
            buffer.Length,
            IntPtr.Zero,
            0,
            out _,
            IntPtr.Zero);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        IntPtr lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        IntPtr hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(
        SafeFileHandle hDevice,
        uint dwIoControlCode,
        byte[] lpInBuffer,
        int nInBufferSize,
        IntPtr lpOutBuffer,
        int nOutBufferSize,
        out int lpBytesReturned,
        IntPtr lpOverlapped);
}
