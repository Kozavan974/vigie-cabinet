using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Vigie.Tray;

/// <summary>
/// V de Vigie, noir ou blanc, avec badge triangle orange ou rond rouge.
/// </summary>
internal static class DessinIcone
{
    public static HICON Creer(bool barreClaire, string badge)
    {
        var taille = PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CXSMICON);
        if (taille < 16)
        {
            taille = 16;
        }

        unsafe
        {
            var info = new BITMAPINFO();
            info.bmiHeader.biSize = (uint)sizeof(BITMAPINFOHEADER);
            info.bmiHeader.biWidth = taille;
            info.bmiHeader.biHeight = -taille;
            info.bmiHeader.biPlanes = 1;
            info.bmiHeader.biBitCount = 32;
            info.bmiHeader.biCompression = (uint)BI_COMPRESSION.BI_RGB;

            void* bits = null;
            var couleur = PInvoke.CreateDIBSection(HDC.Null, &info, DIB_USAGE.DIB_RGB_COLORS, &bits, HANDLE.Null, 0);
            if (couleur.IsNull || bits is null)
            {
                return HICON.Null;
            }

            var pixels = (uint*)bits;
            var fond = barreClaire ? 0xFF000000u : 0xFFFFFFFFu;
            for (var i = 0; i < taille * taille; i++)
            {
                pixels[i] = 0;
            }

            DessinerV(pixels, taille, fond);
            DessinerPoint(pixels, taille, fond);
            if (badge == "surveiller")
            {
                DessinerTriangle(pixels, taille);
            }
            else if (badge == "alerte")
            {
                DessinerRond(pixels, taille);
            }

            var masqueOctets = ((taille + 15) / 16) * 2 * taille;
            var masqueBits = new byte[masqueOctets];
            HBITMAP masque;
            fixed (byte* p = masqueBits)
            {
                masque = PInvoke.CreateBitmap(taille, taille, 1, 1, p);
            }

            var iconeInfo = new ICONINFO
            {
                fIcon = true,
                hbmMask = masque,
                hbmColor = couleur,
            };
            var icone = PInvoke.CreateIconIndirect(&iconeInfo);
            PInvoke.DeleteObject(couleur);
            PInvoke.DeleteObject(masque);
            return icone;
        }
    }

    private static unsafe void DessinerV(uint* pixels, int taille, uint couleur)
    {
        var marge = Math.Max(2, taille / 8);
        var haut = taille / 5;
        var bas = taille - marge;
        var milieu = taille / 2;
        for (var y = haut; y <= bas; y++)
        {
            var t = (y - haut) / (double)Math.Max(1, bas - haut);
            var gauche = marge + (int)((milieu - marge) * t);
            var droite = taille - 1 - marge - (int)((milieu - marge) * t);
            Poser(pixels, taille, gauche, y, couleur);
            Poser(pixels, taille, gauche + 1, y, couleur);
            Poser(pixels, taille, droite, y, couleur);
            Poser(pixels, taille, droite - 1, y, couleur);
        }
    }

    private static unsafe void DessinerPoint(uint* pixels, int taille, uint couleur)
    {
        var cx = taille / 2;
        var cy = Math.Max(2, taille / 8);
        var r = Math.Max(1, taille / 16);
        for (var y = cy - r; y <= cy + r; y++)
        {
            for (var x = cx - r; x <= cx + r; x++)
            {
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                {
                    Poser(pixels, taille, x, y, couleur);
                }
            }
        }
    }

    private static unsafe void DessinerTriangle(uint* pixels, int taille)
    {
        const uint orange = 0xFFFF8C00;
        var baseY = taille - 1;
        var haut = taille - Math.Max(6, taille / 2);
        var milieu = taille - Math.Max(4, taille / 4);
        for (var y = haut; y <= baseY; y++)
        {
            var t = (y - haut) / (double)Math.Max(1, baseY - haut);
            var demi = (int)(t * Math.Max(3, taille / 4));
            for (var x = milieu - demi; x <= milieu + demi; x++)
            {
                Poser(pixels, taille, x, y, orange);
            }
        }
    }

    private static unsafe void DessinerRond(uint* pixels, int taille)
    {
        const uint rouge = 0xFFE81123;
        var r = Math.Max(3, taille / 4);
        var cx = taille - r - 1;
        var cy = taille - r - 1;
        for (var y = cy - r; y <= cy + r; y++)
        {
            for (var x = cx - r; x <= cx + r; x++)
            {
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                {
                    Poser(pixels, taille, x, y, rouge);
                }
            }
        }
    }

    private static unsafe void Poser(uint* pixels, int taille, int x, int y, uint couleur)
    {
        if ((uint)x >= (uint)taille || (uint)y >= (uint)taille)
        {
            return;
        }

        pixels[(y * taille) + x] = couleur;
    }
}
