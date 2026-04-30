// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Test-only IKeyboardHookBridge implementation. Item 5 (the C++ low-level
// hook) ships RealKeyboardHookBridge as a swap-in for production. This
// implementation is what the orchestration pipeline's unit tests bind to.
using System;

namespace SnipSnap.Capture;

/// <summary>
/// In-memory test bridge that fires <see cref="HotkeyFired"/> on demand via
/// <see cref="FireForTest"/>. <see cref="Register"/> and <see cref="Unregister"/>
/// are no-ops — there's no real low-level hook installed.
/// </summary>
public sealed class TestKeyboardHookBridge : IKeyboardHookBridge
{
    public event EventHandler<HotkeyFiredEventArgs>? HotkeyFired;

    public bool InterceptWinShiftS { get; set; } = true;

    public void Register()
    {
        // No-op: the test bridge has no real hook to install.
    }

    public void Unregister()
    {
        // No-op: nothing to uninstall.
    }

    /// <summary>
    /// Synchronously raise <see cref="HotkeyFired"/> with the current UTC
    /// timestamp. Used by unit tests to drive the pipeline.
    /// </summary>
    public void FireForTest()
    {
        FireForTest(DateTimeOffset.UtcNow);
    }

    /// <summary>
    /// Synchronously raise <see cref="HotkeyFired"/> with an explicit
    /// timestamp. Used by unit tests that need to control time
    /// (e.g. asserting TTL eviction).
    /// </summary>
    public void FireForTest(DateTimeOffset timestamp)
    {
        HotkeyFired?.Invoke(this, new HotkeyFiredEventArgs(timestamp));
    }
}
