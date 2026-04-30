// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Win32 P/Invoke declarations for foreground-window snapshotting. Per
// spec.md > Components > SS-1.2: GetForegroundWindow + GetWindowText +
// GetWindowThreadProcessId + QueryFullProcessImageName + MonitorFromWindow +
// GetMonitorInfo + GetDpiForMonitor + GetClassName. Uses LibraryImport
// source-gen attributes (.NET 7+ idiom) — faster + AOT-friendly + analyzers
// clean, vs the legacy DllImport.
using System;
using System.Runtime.InteropServices;

namespace SnipSnap.Capture;

internal static partial class NativeMethods
{
    public const int MonitorDefaultToNearest = 0x00000002;
    public const int MdtEffectiveDpi = 0;
    public const int CchDeviceName = 32;

    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MonitorInfoExW
    {
        public int CbSize;
        public Rect RcMonitor;
        public Rect RcWork;
        public uint DwFlags;

        // Wide-char device name so non-ASCII display names round-trip cleanly.
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CchDeviceName)]
        public string SzDevice;
    }

    [LibraryImport("user32.dll")]
    public static partial IntPtr GetForegroundWindow();

    [LibraryImport("user32.dll", EntryPoint = "GetWindowTextW", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int GetWindowText(IntPtr hwnd, [Out] char[] buffer, int maxCount);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowTextLengthW")]
    public static partial int GetWindowTextLength(IntPtr hwnd);

    [LibraryImport("user32.dll", EntryPoint = "GetClassNameW", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int GetClassName(IntPtr hwnd, [Out] char[] buffer, int maxCount);

    [LibraryImport("user32.dll")]
    public static partial uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);

    [LibraryImport("user32.dll")]
    public static partial IntPtr MonitorFromWindow(IntPtr hwnd, int flags);

    // GetMonitorInfo's MONITORINFOEX struct contains a fixed-size inline char
    // buffer (szDevice) — that pattern isn't supported by LibraryImport's
    // source-generated marshaller, so we keep the legacy DllImport here. The
    // rest of the surface uses LibraryImport.
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfoExW lpmi);

    [LibraryImport("Shcore.dll")]
    public static partial int GetDpiForMonitor(IntPtr hMonitor, int dpiType, out uint dpiX, out uint dpiY);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    public static partial IntPtr OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint pid);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool CloseHandle(IntPtr hObject);

    [LibraryImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool QueryFullProcessImageName(IntPtr hProcess, uint flags, [Out] char[] buffer, ref uint size);

    public delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdc, ref Rect lprcMonitor, IntPtr dwData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

    public const uint ProcessQueryLimitedInformation = 0x00001000;
}
