using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// The app's icon in the notification area, by the Windows API itself (no WinForms): double-click opens the window,
/// the right button (or the keyboard's menu key) opens a native menu. It is added again if Explorer restarts and
/// removed when the app exits.
/// </summary>
public sealed class Tray : IDisposable
{
    public sealed record Item(string Text, Action Run, bool Checked = false);

    private const int CallbackMessage = 0x8000 + 0x31; // WM_APP + 0x31
    private readonly HwndSource _source;
    private readonly Func<IReadOnlyList<Item?>> _menu; // null = separator
    private readonly Action _open;
    private readonly int _taskbarCreated = RegisterWindowMessage("TaskbarCreated");
    private IntPtr _icon;
    private bool _shown, _wanted;

    public Tray(HwndSource source, Action open, Func<IReadOnlyList<Item?>> menu)
    {
        _source = source; _open = open; _menu = menu;
        _source.AddHook(Hook);
    }

    public bool Visible
    {
        get => _wanted;
        set { if (value != _wanted) { _wanted = value; if (value) _ = AddAsync(); else Remove(); } }
    }

    /// <summary>At sign-in the taskbar may not answer yet: tried again for a minute (and at once when Explorer says it is there).</summary>
    private async Task AddAsync()
    {
        for (var i = 0; i < 30 && _wanted && !_shown; i++)
        {
            if (i > 0) await Task.Delay(2000);
            if (_wanted && !_shown) Add();
        }
    }

    private void Add()
    {
        if (_icon == IntPtr.Zero)
        {
            // the small-icon size for this screen's DPI, from the app's own .exe icon
            var size = GetSystemMetricsForDpi(49 /* SM_CXSMICON */, GetDpiForWindow(_source.Handle));
            SHDefExtractIcon(Environment.ProcessPath!, 0, 0, out _, out _icon, (uint)(size << 16 | size));
        }
        var d = Data();
        d.uFlags = 0x1 | 0x2 | 0x4 | 0x80; // NIF_MESSAGE | NIF_ICON | NIF_TIP | NIF_SHOWTIP
        _shown = Shell_NotifyIcon(0 /* NIM_ADD */, ref d);
        if (!_shown) return;
        d.uVersion = 4; // NOTIFYICON_VERSION_4: WM_CONTEXTMENU and keyboard selection
        Shell_NotifyIcon(4 /* NIM_SETVERSION */, ref d);
    }

    private void Remove()
    {
        var d = Data();
        Shell_NotifyIcon(2 /* NIM_DELETE */, ref d);
        _shown = false;
    }

    private NOTIFYICONDATA Data() => new()
    {
        cbSize = Marshal.SizeOf<NOTIFYICONDATA>(), hWnd = _source.Handle, uID = 1, uCallbackMessage = CallbackMessage, hIcon = _icon, szTip = Core.AppInfo.Name,
    };

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == _taskbarCreated && _wanted) { _shown = false; Add(); } // Explorer (re)started: there is no icon
        if (msg != CallbackMessage) return IntPtr.Zero;
        switch ((int)(l.ToInt64() & 0xFFFF))
        {
            case 0x203: // WM_LBUTTONDBLCLK
            case 0x401: // NIN_KEYSELECT (Enter on the focused icon)
                _open();
                handled = true;
                break;
            case 0x7B: // WM_CONTEXTMENU
                ShowMenu();
                handled = true;
                break;
        }
        return IntPtr.Zero;
    }

    private void ShowMenu()
    {
        var items = _menu();
        var menu = CreatePopupMenu();
        try
        {
            for (var i = 0; i < items.Count; i++)
                if (items[i] is { } it) AppendMenu(menu, it.Checked ? 0x8u : 0u /* MF_CHECKED */, (UIntPtr)(i + 1), it.Text);
                else AppendMenu(menu, 0x800 /* MF_SEPARATOR */, UIntPtr.Zero, null);
            GetCursorPos(out var p);
            SetForegroundWindow(_source.Handle); // so the menu closes when the user clicks elsewhere
            Theme.ApplyToMenus();
            var rtl = Localization.Loc.IsRtl ? 0x8000u /* TPM_LAYOUTRTL */ : 0;
            var chosen = TrackPopupMenuEx(menu, 0x100 /* TPM_RETURNCMD */ | 0x2 /* TPM_RIGHTBUTTON */ | rtl, p.X, p.Y, _source.Handle, IntPtr.Zero);
            PostMessage(_source.Handle, 0, IntPtr.Zero, IntPtr.Zero); // WM_NULL, as Windows asks after a tray menu
            if (chosen > 0 && items[chosen - 1] is { } c) c.Run();
        }
        finally { DestroyMenu(menu); }
    }

    public void Dispose()
    {
        _wanted = false;
        if (_shown) Remove();
        _source.RemoveHook(Hook);
        if (_icon != IntPtr.Zero) { DestroyIcon(_icon); _icon = IntPtr.Zero; }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATA
    {
        public int cbSize; public IntPtr hWnd; public int uID; public int uFlags; public int uCallbackMessage; public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public int dwState; public int dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public int uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public int dwInfoFlags; public Guid guidItem; public IntPtr hBalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern bool Shell_NotifyIcon(int message, ref NOTIFYICONDATA data);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern int SHDefExtractIcon(string file, int index, uint flags, out IntPtr large, out IntPtr small, uint sizes);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int RegisterWindowMessage(string name);
    [DllImport("user32.dll")] private static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool AppendMenu(IntPtr menu, uint flags, UIntPtr id, string? text);
    [DllImport("user32.dll")] private static extern int TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr hwnd, IntPtr tpm);
    [DllImport("user32.dll")] private static extern bool DestroyMenu(IntPtr menu);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] private static extern int GetSystemMetricsForDpi(int index, uint dpi);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
}
