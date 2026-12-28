using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// A window's size and place as "left,top,right,bottom" in screen pixels, kept and restored by Windows itself, which moves
/// the window onto a screen that is there when the one it was on is gone. It always comes back as a normal window, never maximized.
/// </summary>
public static class WindowPlace
{
    public static string? Of(Window w)
    {
        var p = new Placement { Length = Marshal.SizeOf<Placement>() };
        return GetWindowPlacement(new WindowInteropHelper(w).Handle, ref p) && p.Right > p.Left && p.Bottom > p.Top ? FormattableString.Invariant($"{p.Left},{p.Top},{p.Right},{p.Bottom}") : null;
    }

    public static void Restore(Window w, string? place)
    {
        if (place?.Split(',') is not { Length: 4 } parts || !parts.All(x => int.TryParse(x, out _))) return;
        var n = parts.Select(int.Parse).ToArray();
        if (n[2] - n[0] < 200 || n[3] - n[1] < 50) return;
        var p = new Placement { Length = Marshal.SizeOf<Placement>(), Show = 0 /* size and place only; the app shows it */, Left = n[0], Top = n[1], Right = n[2], Bottom = n[3] };
        SetWindowPlacement(new WindowInteropHelper(w).Handle, ref p);
    }

    /// <summary>The free part of the screen the window is on, in the window's own units.</summary>
    public static Rect WorkArea(Window w)
    {
        var info = new Monitor { Size = Marshal.SizeOf<Monitor>() };
        if (!GetMonitorInfo(MonitorFromWindow(new WindowInteropHelper(w).Handle, 2 /* nearest */), ref info)) return SystemParameters.WorkArea;
        var s = System.Windows.Media.VisualTreeHelper.GetDpi(w).DpiScaleX;
        return new Rect(info.Left / s, info.Top / s, (info.Right - info.Left) / s, (info.Bottom - info.Top) / s);
    }

    /// <summary>Moves the window up when its lower edge would leave the screen. It starts from where the window really is: after a change of scaling, WPF's Left and Top still count in the old one.</summary>
    public static void MoveUpInto(Window w, double height)
    {
        var h = new WindowInteropHelper(w).Handle;
        if (!GetWindowRect(h, out var at)) return;
        var s = System.Windows.Media.VisualTreeHelper.GetDpi(w).DpiScaleX;
        var work = WorkArea(w);
        if (at.Top + height * s > work.Bottom * s + 1) SetWindowPos(h, IntPtr.Zero, at.Left, (int)Math.Round(Math.Max(work.Top, work.Bottom - height) * s), 0, 0, 0x15 /* no resizing, no reordering, no focus */);
    }

    /// <summary>The user chooses the width only: no maximizing, and while a side is dragged the height follows (<paramref name="heightFor"/>).</summary>
    public static void OnlySides(Window w, Func<double, double> heightFor)
    {
        const int Style = -16, MaximizeBox = 0x10000, Sizing = 0x214;
        var h = new WindowInteropHelper(w).Handle;
        SetWindowLongPtr(h, Style, GetWindowLongPtr(h, Style) & ~MaximizeBox);
        HwndSource.FromHwnd(h)!.AddHook((IntPtr _, int msg, IntPtr _, IntPtr l, ref bool handled) =>
        {
            if (msg != Sizing) return IntPtr.Zero;
            var r = Marshal.PtrToStructure<Edges>(l);
            var s = System.Windows.Media.VisualTreeHelper.GetDpi(w).DpiScaleX;
            r.Bottom = r.Top + (int)Math.Round(heightFor((r.Right - r.Left) / s) * s);
            Marshal.StructureToPtr(r, l, false);
            handled = true;
            return 1;
        });
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Edges { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Monitor { public int Size, FullLeft, FullTop, FullRight, FullBottom, Left, Top, Right, Bottom, Flags; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Placement { public int Length, Flags, Show, MinX, MinY, MaxX, MaxY, Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] private static extern bool GetWindowPlacement(IntPtr h, ref Placement p);
    [DllImport("user32.dll")] private static extern bool SetWindowPlacement(IntPtr h, ref Placement p);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr h, out Edges r);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int width, int height, int flags);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr h, int flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(IntPtr monitor, ref Monitor info);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern nint GetWindowLongPtr(IntPtr h, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern nint SetWindowLongPtr(IntPtr h, int index, nint value);
}
