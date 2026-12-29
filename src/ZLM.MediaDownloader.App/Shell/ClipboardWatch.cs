using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using ZLM.MediaDownloader.Core;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// Copied links, as Windows reports them (AddClipboardFormatListener, Windows 10 and 11), to a window of its own that is never
/// shown: whether the app's window is open, minimized or hidden makes no difference. The clipboard is read by the Windows API
/// itself, because WPF's Clipboard makes the whole app wait up to a second when another program holds it. Only text is
/// read, only its beginning, and never what a password manager marked as private; anything but a link is dropped at once.
/// </summary>
public sealed class ClipboardWatch : IDisposable
{
    private const int WM_CLIPBOARDUPDATE = 0x031D, WM_POWERBROADCAST = 0x0218, PBT_APMRESUMEAUTOMATIC = 0x12;
    private const uint CF_UNICODETEXT = 13;
    private const int MaxChars = 4096; // longer than any link UrlText.Copied accepts

    /// <summary>Milliseconds before each try while the program that copied still holds the clipboard; the app goes on meanwhile.</summary>
    private static readonly int[] Tries = [0, 20, 50, 100, 200, 400, 800];

    private static readonly uint[] Private = [RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing"), RegisterClipboardFormat("Clipboard Viewer Ignore")];

    private readonly HwndSource _source;
    private readonly Action<string, bool> _link;
    /// <summary>Twice a minute: do Windows' messages still arrive? It compares one number and does not open the clipboard.</summary>
    private readonly DispatcherTimer _check = new() { Interval = TimeSpan.FromSeconds(30) };
    private bool _on, _listening;
    private uint _seen;
    private int _turn;

    /// <param name="link">Gets the link, and whether Windows' message for it was missed (found by the check).</param>
    public ClipboardWatch(Action<string, bool> link)
    {
        _link = link;
        _source = new HwndSource(new HwndSourceParameters("ZLM Media Downloader clipboard", 0, 0) { WindowStyle = unchecked((int)0x80000000) /* WS_POPUP, not visible */ });
        _source.AddHook(Hook);
        _check.Tick += (_, _) => Check();
    }

    public bool On
    {
        get => _on;
        set
        {
            if (value == _on) return;
            _on = value;
            _seen = GetClipboardSequenceNumber(); // what was copied before is not looked at
            if (value) { Listen(); _check.Start(); }
            else { _check.Stop(); _turn++; RemoveClipboardFormatListener(_source.Handle); _listening = false; FileLog.Info("Clipboard: not watched"); }
        }
    }

    private void Listen()
    {
        RemoveClipboardFormatListener(_source.Handle);
        _listening = AddClipboardFormatListener(_source.Handle);
        FileLog.Info(_listening ? $"Clipboard: watched ({Environment.OSVersion.Version})" : $"Clipboard: Windows refused the listener ({Marshal.GetLastPInvokeError()}); tried again in {_check.Interval.TotalSeconds:0} s");
    }

    /// <summary>After sleep, and twice a minute: listens again if Windows no longer reports copies, and looks at the one that was missed.</summary>
    private void Check()
    {
        if (!_on || _listening && GetClipboardSequenceNumber() == _seen) return;
        Listen();
        if (GetClipboardSequenceNumber() != _seen) Read(missed: true);
    }

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == WM_CLIPBOARDUPDATE) _source.Dispatcher.BeginInvoke(() => Read(missed: false));
        else if (msg == WM_POWERBROADCAST && w == PBT_APMRESUMEAUTOMATIC) _source.Dispatcher.BeginInvoke(() => { if (_on) { Listen(); Check(); } });
        return IntPtr.Zero;
    }

    private async void Read(bool missed)
    {
        var turn = ++_turn;
        foreach (var wait in Tries)
        {
            if (wait > 0) await Task.Delay(wait);
            if (!_on || turn != _turn) return; // switched off, or a newer copy is being read
            if (!TryRead(out var text)) continue;
            _seen = GetClipboardSequenceNumber();
            if (UrlText.Copied(text) is { } url) _link(url, missed);
            return;
        }
        FileLog.Info("Clipboard: held by another program; looked at again shortly"); // _seen is unchanged: the check comes back to it
    }

    /// <summary>false = another program holds the clipboard. Without text, or with something private, there is nothing to read.</summary>
    private bool TryRead(out string? text)
    {
        text = null;
        if (!IsClipboardFormatAvailable(CF_UNICODETEXT) || Private.Any(f => f != 0 && IsClipboardFormatAvailable(f))) return true;
        if (!OpenClipboard(_source.Handle)) return false;
        try
        {
            var data = GetClipboardData(CF_UNICODETEXT);
            if (data == IntPtr.Zero) return false;
            var p = GlobalLock(data);
            if (p == IntPtr.Zero) return false;
            try
            {
                var chars = Marshal.PtrToStringUni(p, (int)Math.Min(GlobalSize(data) / 2, MaxChars));
                var end = chars.IndexOf('\0');
                text = end < 0 ? chars : chars[..end];
                return true;
            }
            finally { GlobalUnlock(data); }
        }
        finally { CloseClipboard(); }
    }

    public void Dispose()
    {
        On = false;
        _source.Dispose();
    }

    [DllImport("user32.dll", SetLastError = true)] private static extern bool AddClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterClipboardFormat(string name);
    [DllImport("user32.dll")] private static extern bool IsClipboardFormatAvailable(uint format);
    [DllImport("user32.dll")] private static extern bool OpenClipboard(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern IntPtr GetClipboardData(uint format);
    [DllImport("user32.dll")] private static extern bool CloseClipboard();
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalLock(IntPtr memory);
    [DllImport("kernel32.dll")] private static extern bool GlobalUnlock(IntPtr memory);
    [DllImport("kernel32.dll")] private static extern nuint GlobalSize(IntPtr memory);
}
