// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-1.1. Item 5 (the C++ low-level keyboard hook +
// WinRT IDL) implements this interface; item 4 ships a TestKeyboardHookBridge
// so the orchestration pipeline tests pass without the C++ DLL.
using System;

namespace SnipSnap.Capture;

/// <summary>
/// Payload passed to <see cref="IKeyboardHookBridge.HotkeyFired"/>. The actual
/// foreground snapshot is taken synchronously inside the subscriber, NOT in
/// the bridge itself — keep the bridge's hot path empty so the C++ low-level
/// hook (item 5) returns to <c>CallNextHookEx</c> within the
/// 5ms budget per Story 1.1 acceptance.
/// </summary>
public sealed record HotkeyFiredEventArgs(DateTimeOffset Timestamp);

/// <summary>
/// Abstraction over the low-level keyboard hook for the Win+Shift+S chord. The
/// real implementation lives in <c>SnipSnapKeyboardService</c> (item 5, C++ DLL
/// + WinRT IDL). The capture lib consumes this interface so the orchestration
/// pipeline (<see cref="ScreenshotPipeline"/>) can be unit-tested against
/// <see cref="TestKeyboardHookBridge"/>.
/// </summary>
public interface IKeyboardHookBridge
{
    /// <summary>
    /// Raised by the low-level hook when the configured chord (Win+Shift+S
    /// by default) is detected. The event handler is expected to snapshot the
    /// foreground window synchronously and return promptly so the hook can
    /// forward the keystroke to Snipping Tool (KTD-4).
    /// </summary>
    event EventHandler<HotkeyFiredEventArgs> HotkeyFired;

    /// <summary>
    /// Install the hook. No-op for <see cref="TestKeyboardHookBridge"/>;
    /// item 5's <c>RealKeyboardHookBridge</c> calls <c>SetWindowsHookEx</c>.
    /// </summary>
    void Register();

    /// <summary>
    /// Remove the hook. Idempotent.
    /// </summary>
    void Unregister();

    /// <summary>
    /// When <c>true</c>, the hook intercepts Win+Shift+S to snapshot context
    /// before forwarding the keystroke. When <c>false</c>, the hook is a
    /// no-op and the pipeline degrades to FileSystemWatcher-only mode (no
    /// matched context → timestamp-only filename, no metadata) — see Story 1.1
    /// edge case. Settings-driven.
    /// </summary>
    bool InterceptWinShiftS { get; set; }
}
