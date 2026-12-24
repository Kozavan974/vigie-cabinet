using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Vigie.Texts;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Vigie.Tray;

/// <summary>
/// Icône de la zone de notification, sans WPF.
/// </summary>
internal sealed class IconeBarre : IDisposable
{
    private const uint MessageIcone = 0x8000 + 1;
    private const uint MessageEtat = 0x8000 + 2;
    private const uint IdOuvrir = 1;
    private const uint IdVerifier = 2;
    private const uint IdFermer = 3;
    private const int NinSelect = 0x0400;
    private const int NinKeySelect = 0x0401;
    private const uint NotifyIconVersion4 = 4;

    private static IconeBarre? _instance;

    private readonly LiaisonCanal _liaison = new();
    private HWND _fenetre;
    private HICON _icone;
    private uint _messageBarre;
    private string _badge = "aucun";
    private string _phrase = "accueil.tout_va_bien";
    private bool _serviceJoignable;
    private bool _dispose;

    public unsafe void Executer()
    {
        _instance = this;
        var module = PInvoke.GetModuleHandle((string?)null);
        var instance = new HINSTANCE(module.DangerousGetHandle());
        _messageBarre = PInvoke.RegisterWindowMessage("TaskbarCreated");

        const string classe = "Vigie.Tray.Fenetre";
        unsafe
        {
            fixed (char* nomClasse = classe)
            {
                var wc = new WNDCLASSW
                {
                    lpfnWndProc = &Procedure,
                    hInstance = instance,
                    lpszClassName = nomClasse,
                };
                PInvoke.RegisterClass(wc);
            }
        }

        _fenetre = PInvoke.CreateWindowEx(
            0,
            classe,
            "",
            WINDOW_STYLE.WS_POPUP,
            0,
            0,
            0,
            0,
            HWND.Null,
            null,
            module,
            null);

        if (_fenetre.IsNull)
        {
            return;
        }

        _serviceJoignable = false;
        AjouterIcone();
        _liaison.Demarrer(SurEtat, SurAbsence);

        MSG message;
        while (true)
        {
            var lu = PInvoke.GetMessage(&message, HWND.Null, 0, 0);
            if (lu == 0 || lu == -1)
            {
                break;
            }

            PInvoke.TranslateMessage(message);
            PInvoke.DispatchMessage(message);
        }
    }

    public void Dispose()
    {
        if (_dispose)
        {
            return;
        }

        _dispose = true;
        _liaison.Dispose();
        RetirerIcone();
        if (!_icone.IsNull)
        {
            PInvoke.DestroyIcon(_icone);
            _icone = HICON.Null;
        }

        if (!_fenetre.IsNull)
        {
            PInvoke.DestroyWindow(_fenetre);
            _fenetre = HWND.Null;
        }

        _instance = null;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvStdcall)])]
    private static LRESULT Procedure(HWND hwnd, uint msg, WPARAM wParam, LPARAM lParam)
    {
        var self = _instance;
        if (self is null)
        {
            return PInvoke.DefWindowProc(hwnd, msg, wParam, lParam);
        }

        return self.Traiter(hwnd, msg, wParam, lParam);
    }

    private LRESULT Traiter(HWND hwnd, uint msg, WPARAM wParam, LPARAM lParam)
    {
        if (msg == _messageBarre)
        {
            AjouterIcone();
            return new LRESULT(0);
        }

        switch (msg)
        {
            case MessageIcone:
                TraiterIcone((int)(lParam.Value & 0xFFFF));
                return new LRESULT(0);
            case MessageEtat:
                RafraichirIcone();
                return new LRESULT(0);
            case 0x001A: // WM_SETTINGCHANGE
                RafraichirIcone();
                return new LRESULT(0);
            case 0x0002: // WM_DESTROY
                PInvoke.PostQuitMessage(0);
                return new LRESULT(0);
            default:
                return PInvoke.DefWindowProc(hwnd, msg, wParam, lParam);
        }
    }

    private void TraiterIcone(int evenement)
    {
        if (evenement is NinSelect or NinKeySelect or 0x0202)
        {
            OuvrirFenetre();
            return;
        }

        if (evenement is 0x007B or 0x0205)
        {
            AfficherMenu();
        }
    }

    private void SurEtat(string badge, string phrase)
    {
        _badge = badge is "surveiller" or "alerte" ? badge : "aucun";
        _phrase = string.IsNullOrWhiteSpace(phrase) ? "accueil.tout_va_bien" : phrase;
        _serviceJoignable = true;
        if (!_fenetre.IsNull)
        {
            PInvoke.PostMessage(_fenetre, MessageEtat, 0, 0);
        }
    }

    private void SurAbsence()
    {
        _serviceJoignable = false;
        _badge = "aucun";
        if (!_fenetre.IsNull)
        {
            PInvoke.PostMessage(_fenetre, MessageEtat, 0, 0);
        }
    }

    private unsafe void AjouterIcone()
    {
        RafraichirHandleIcone();
        var donnees = CreerDonnees();
        PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_ADD, &donnees);
        donnees.Anonymous.uVersion = NotifyIconVersion4;
        PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_SETVERSION, &donnees);
    }

    private unsafe void RafraichirIcone()
    {
        RafraichirHandleIcone();
        var donnees = CreerDonnees();
        PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_MODIFY, &donnees);
    }

    private unsafe void RetirerIcone()
    {
        if (_fenetre.IsNull)
        {
            return;
        }

        var donnees = new NOTIFYICONDATAW
        {
            cbSize = (uint)sizeof(NOTIFYICONDATAW),
            hWnd = _fenetre,
            uID = 1,
        };
        PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_DELETE, &donnees);
    }

    private unsafe NOTIFYICONDATAW CreerDonnees()
    {
        var donnees = new NOTIFYICONDATAW
        {
            cbSize = (uint)sizeof(NOTIFYICONDATAW),
            hWnd = _fenetre,
            uID = 1,
            uFlags = NOTIFY_ICON_DATA_FLAGS.NIF_MESSAGE
                | NOTIFY_ICON_DATA_FLAGS.NIF_ICON
                | NOTIFY_ICON_DATA_FLAGS.NIF_TIP
                | NOTIFY_ICON_DATA_FLAGS.NIF_SHOWTIP,
            uCallbackMessage = MessageIcone,
            hIcon = _icone,
        };

        var texte = TexteInfobulle();
        var max = donnees.szTip.Length - 1;
        var n = Math.Min(texte.Length, max);
        for (var i = 0; i < n; i++)
        {
            donnees.szTip[i] = texte[i];
        }

        donnees.szTip[n] = '\0';
        return donnees;
    }

    private void RafraichirHandleIcone()
    {
        var nouvelle = DessinIcone.Creer(ThemeBarre.BarreClaire(), _serviceJoignable ? _badge : "aucun");
        if (!_icone.IsNull)
        {
            PInvoke.DestroyIcon(_icone);
        }

        _icone = nouvelle;
    }

    private string TexteInfobulle()
    {
        if (!_serviceJoignable)
        {
            return Textes.Lire("icone.service_absent");
        }

        try
        {
            return Textes.Lire(_phrase);
        }
        catch (InvalidOperationException)
        {
            return Textes.Lire("accueil.tout_va_bien");
        }
    }

    private static void OuvrirFenetre()
    {
        var dossier = Path.GetDirectoryName(Environment.ProcessPath);
        if (string.IsNullOrWhiteSpace(dossier))
        {
            return;
        }

        var application = Path.Combine(dossier, "Vigie.App.exe");
        if (!File.Exists(application))
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = application,
            WorkingDirectory = dossier,
            UseShellExecute = true,
        });
    }

    private unsafe void AfficherMenu()
    {
        var menu = PInvoke.CreatePopupMenu();
        if (menu.IsNull)
        {
            return;
        }

        using var menuSafe = new HandleMenu(menu);
        try
        {
            PInvoke.AppendMenu(menuSafe, MENU_ITEM_FLAGS.MF_STRING, IdOuvrir, Textes.Lire("icone.menu.ouvrir"));
            PInvoke.AppendMenu(menuSafe, MENU_ITEM_FLAGS.MF_STRING, IdVerifier, Textes.Lire("icone.menu.verifier"));
            PInvoke.AppendMenu(menuSafe, MENU_ITEM_FLAGS.MF_STRING, IdFermer, Textes.Lire("icone.menu.fermer"));
            PInvoke.SetForegroundWindow(_fenetre);
            PInvoke.GetCursorPos(out var point);
            var choix = PInvoke.TrackPopupMenu(
                menu,
                TRACK_POPUP_MENU_FLAGS.TPM_RIGHTBUTTON | TRACK_POPUP_MENU_FLAGS.TPM_RETURNCMD,
                point.X,
                point.Y,
                0,
                _fenetre,
                null);
            PInvoke.PostMessage(_fenetre, 0, 0, 0);
            if (choix == IdOuvrir)
            {
                OuvrirFenetre();
            }
            else if (choix == IdVerifier)
            {
                _liaison.DemanderVerification();
            }
            else if (choix == IdFermer)
            {
                PInvoke.DestroyWindow(_fenetre);
            }
        }
        finally
        {
            PInvoke.DestroyMenu(menu);
        }
    }

    private sealed class HandleMenu : SafeHandleZeroOrMinusOneIsInvalid
    {
        public HandleMenu(HMENU menu)
            : base(ownsHandle: false)
        {
            SetHandle(menu);
        }

        protected override bool ReleaseHandle() => true;
    }
}
