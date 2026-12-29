using System.Runtime.Versioning;
using Microsoft.Win32;

namespace ZLM.MediaDownloader.Core;

/// <summary>
/// "Start with Windows": this user's Run key, which Windows reads at sign-in and lists under Settings, Apps, Startup. No
/// service, no task, no administrator. The entry itself is the setting (nothing is kept in settings.json), so the app always
/// shows what Windows will do. Windows notes there when the user turned the app off; that note is only read, never changed.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsStart(string name, string command, string root = @"Software\Microsoft\Windows\CurrentVersion")
{
    /// <summary>Passed by Windows at sign-in only: the app starts next to the clock, without a window.</summary>
    public const string Argument = "--startup";

    private string Run => root + @"\Run";
    private string Approved => root + @"\Explorer\StartupApproved\Run";

    /// <summary>Entered for this copy of the app.</summary>
    private bool Entered
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(Run); return string.Equals(k?.GetValue(name) as string, command, StringComparison.OrdinalIgnoreCase); }
    }

    /// <summary>The user switched it off in Windows (Settings or Task Manager): an odd first byte.</summary>
    public bool OffInWindows
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(Approved); return k?.GetValue(name) is byte[] { Length: > 0 } b && (b[0] & 1) == 1; }
    }

    public bool IsOn => Entered && !OffInWindows;

    public void Set(bool on)
    {
        using var k = Registry.CurrentUser.CreateSubKey(Run);
        if (on) k.SetValue(name, command);
        else k.DeleteValue(name, throwOnMissingValue: false);
    }
}
