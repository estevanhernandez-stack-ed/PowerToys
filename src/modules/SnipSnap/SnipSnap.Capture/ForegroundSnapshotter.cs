// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-1.2. Single synchronous Win32 sequence to
// produce a CaptureContext for the foreground window. Story 1.1 acceptance:
// ≤ 5ms target, measured via Stopwatch.GetTimestamp.
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using SnipSnap.Schema;

namespace SnipSnap.Capture;

/// <summary>
/// Foreground-window snapshotter. The orchestration pipeline calls
/// <see cref="Snapshot"/> synchronously from inside the keyboard-hook callback
/// to capture context before Snipping Tool's overlay activates. Returns
/// <c>null</c> if no foreground window is available (locked screen, secure
/// desktop, UAC) — the pipeline falls back to FileSystemWatcher-only mode
/// (Story 1.1 edge case).
/// </summary>
public sealed class ForegroundSnapshotter
{
    /// <summary>Microseconds elapsed during the last <see cref="Snapshot"/>.
    /// Internal — used by tests to assert the 5ms budget per Story 1.1.</summary>
    internal long LastSnapshotMicros { get; private set; }

    /// <summary>
    /// Take a single foreground-window snapshot. Returns <c>null</c> if the
    /// system has no foreground window (locked screen / secure desktop) OR if
    /// any required Win32 call fails (UAC-elevated foreground denies
    /// <c>QueryFullProcessImageName</c>). The pipeline degrades gracefully —
    /// no exception escapes.
    /// </summary>
    public CaptureContext? Snapshot()
    {
        var startTicks = Stopwatch.GetTimestamp();
        try
        {
            return SnapshotCore();
        }
        catch (Win32Exception)
        {
            // GetWindowText / QueryFullProcessImageName can throw on
            // UAC-elevated windows or secure desktop. KTD-5 fail-closed —
            // return null and let the pipeline fall back.
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        finally
        {
            var elapsed = Stopwatch.GetTimestamp() - startTicks;
            LastSnapshotMicros = (elapsed * 1_000_000L) / Stopwatch.Frequency;
        }
    }

    private CaptureContext? SnapshotCore()
    {
        var hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
        {
            return null;
        }

        var rawTitle = ReadWindowText(hwnd);
        var windowClass = ReadWindowClass(hwnd);

        _ = NativeMethods.GetWindowThreadProcessId(hwnd, out var pid);
        if (pid == 0)
        {
            return null;
        }

        var processPath = ReadProcessPath(pid);
        var processName = string.IsNullOrEmpty(processPath)
            ? string.Empty
            : Path.GetFileName(processPath);

        var monitor = NativeMethods.MonitorFromWindow(hwnd, NativeMethods.MonitorDefaultToNearest);
        var (monitorIndex, dpiScale, geometry) = ReadMonitorInfo(monitor);

        return new CaptureContext(
            CapturedAt: DateTimeOffset.UtcNow,
            ProcessName: processName,
            ProcessPath: processPath,
            WindowClass: windowClass,
            RawTitle: rawTitle,
            MonitorIndex: monitorIndex,
            MonitorDpiScale: dpiScale,
            MonitorGeometry: geometry,
            SnipType: SnipType.Unknown);
    }

    private static string ReadWindowText(IntPtr hwnd)
    {
        var len = NativeMethods.GetWindowTextLength(hwnd);
        if (len <= 0)
        {
            return string.Empty;
        }

        // GetWindowText is documented to need len+1 for the null terminator.
        var buffer = new char[len + 1];
        var copied = NativeMethods.GetWindowText(hwnd, buffer, buffer.Length);
        if (copied <= 0)
        {
            return string.Empty;
        }

        return new string(buffer, 0, copied);
    }

    private static string? ReadWindowClass(IntPtr hwnd)
    {
        // 256 is the max class name length per WNDCLASSEX docs.
        var buffer = new char[256];
        var copied = NativeMethods.GetClassName(hwnd, buffer, buffer.Length);
        if (copied <= 0)
        {
            return null;
        }

        return new string(buffer, 0, copied);
    }

    private static string ReadProcessPath(uint pid)
    {
        var hProcess = NativeMethods.OpenProcess(NativeMethods.ProcessQueryLimitedInformation, false, pid);
        if (hProcess == IntPtr.Zero)
        {
            return string.Empty;
        }

        try
        {
            uint size = 1024;
            var buffer = new char[size];
            if (!NativeMethods.QueryFullProcessImageName(hProcess, 0, buffer, ref size))
            {
                return string.Empty;
            }

            return new string(buffer, 0, (int)size);
        }
        finally
        {
            _ = NativeMethods.CloseHandle(hProcess);
        }
    }

    private static (int Index, double DpiScale, string Geometry) ReadMonitorInfo(IntPtr monitor)
    {
        if (monitor == IntPtr.Zero)
        {
            return (0, 1.0, "0x0+0+0");
        }

        var mi = new NativeMethods.MonitorInfoExW
        {
            CbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MonitorInfoExW>(),
        };

        if (!NativeMethods.GetMonitorInfo(monitor, ref mi))
        {
            return (0, 1.0, "0x0+0+0");
        }

        var width = mi.RcMonitor.Right - mi.RcMonitor.Left;
        var height = mi.RcMonitor.Bottom - mi.RcMonitor.Top;
        var geometry = string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"{width}x{height}+{mi.RcMonitor.Left}+{mi.RcMonitor.Top}");

        var dpiScale = 1.0;
        if (NativeMethods.GetDpiForMonitor(monitor, NativeMethods.MdtEffectiveDpi, out var dpiX, out _) == 0)
        {
            dpiScale = dpiX / 96.0;
        }

        var index = ResolveMonitorIndex(monitor);
        return (index, dpiScale, geometry);
    }

    /// <summary>
    /// Enumerate display monitors in their EnumDisplayMonitors order and
    /// return the zero-based index of <paramref name="target"/>. EnumDisplayMonitors
    /// returns monitors in the order defined by the desktop topology, which is
    /// stable enough to use as the metadata.monitor.index value.
    /// </summary>
    private static int ResolveMonitorIndex(IntPtr target)
    {
        var index = -1;
        var counter = 0;
        bool Callback(IntPtr hMonitor, IntPtr hdc, ref NativeMethods.Rect lprcMonitor, IntPtr dwData)
        {
            if (hMonitor == target)
            {
                index = counter;
                return false; // stop enumeration
            }

            counter++;
            return true;
        }

        _ = NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, Callback, IntPtr.Zero);
        return index < 0 ? 0 : index;
    }
}
