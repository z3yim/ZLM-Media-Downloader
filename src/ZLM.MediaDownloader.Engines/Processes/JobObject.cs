using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ZLM.MediaDownloader.Engines.Processes;

/// <summary>
/// A Windows Job Object with KILL_ON_JOB_CLOSE. Every engine process is put in <see cref="Shared"/>; when the app
/// exits for any reason (even a crash or Task Manager kill) Windows closes the handle and kills yt-dlp, ffmpeg and
/// anything they started. On other OSes it does nothing.
/// </summary>
public sealed class JobObject : IDisposable
{
    public static JobObject Shared { get; } = new();

    private IntPtr _handle;

    public JobObject()
    {
        if (!OperatingSystem.IsWindows()) return;
        _handle = CreateJobObjectW(IntPtr.Zero, null);
        if (_handle == IntPtr.Zero) throw new InvalidOperationException($"CreateJobObject failed ({Marshal.GetLastWin32Error()}).");
        var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION { BasicLimitInformation = { LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE } };
        if (!SetInformationJobObject(_handle, JobObjectExtendedLimitInformation, ref info, (uint)Marshal.SizeOf<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>()))
            throw new InvalidOperationException($"SetInformationJobObject failed ({Marshal.GetLastWin32Error()}).");
    }

    public void Attach(Process process)
    {
        if (_handle == IntPtr.Zero) return;
        // shortcut: a child spawned in the microseconds before this call escapes the job; yt-dlp starts ffmpeg much later.
        if (!AssignProcessToJobObject(_handle, process.Handle) && !process.HasExited)
            throw new InvalidOperationException($"AssignProcessToJobObject failed ({Marshal.GetLastWin32Error()}).");
    }

    public void Dispose()
    {
        if (_handle != IntPtr.Zero) { CloseHandle(_handle); _handle = IntPtr.Zero; }
    }

    private const int JobObjectExtendedLimitInformation = 9;
    private const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x2000;

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize, MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass, SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IO_COUNTERS { public ulong A, B, C, D, E, F; }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateJobObjectW(IntPtr attributes, string? name);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref JOBOBJECT_EXTENDED_LIMIT_INFORMATION info, uint length);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);
}
