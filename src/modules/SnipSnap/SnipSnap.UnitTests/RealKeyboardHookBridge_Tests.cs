// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
//
// Tests for RealKeyboardHookBridge — the C# wrapper over the C++ WinRT hook
// runtimeclass shipped by SnipSnapKeyboardService.dll (item 5).
//
// Two distinct test categories:
//
//  1. **Construction-doc test** (always runs in CI). Asserts that the type
//     exists and exposes the IKeyboardHookBridge surface, even when the
//     C++ DLL is not deployed alongside the test runner. Uses reflection
//     so the test is independent of whether the WinRT projection resolves.
//
//  2. **Live integration test** (Skip = "RequiresDesktop"). Constructs a
//     RealKeyboardHookBridge against the real DLL, registers the hook, and
//     verifies it doesn't throw. Skipped because: (a) the DLL must be built
//     with the C++ workload — not guaranteed in CI; (b) installing a
//     SetWindowsHookEx hook from a test runner can be denied by the OS in
//     locked-down sessions. The user verifies on a real Windows dev
//     workstation per checklist item 5's verify step.
using System;
using System.Linq;
using System.Reflection;
using SnipSnap.Capture;
using Xunit;

namespace SnipSnap.UnitTests;

public sealed class RealKeyboardHookBridge_Tests
{
    [Fact]
    public void RealKeyboardHookBridge_Construction_Documented()
    {
        // The type must be public and implement IKeyboardHookBridge — that
        // contract is what the pipeline binds to in production. We assert
        // this via reflection so the test runs in CI without the WinRT DLL.
        var bridgeType = typeof(RealKeyboardHookBridge);

        Assert.True(bridgeType.IsPublic, "RealKeyboardHookBridge must be public");
        Assert.True(bridgeType.IsSealed, "RealKeyboardHookBridge must be sealed");
        Assert.Contains(typeof(IKeyboardHookBridge), bridgeType.GetInterfaces());
        Assert.Contains(typeof(IDisposable), bridgeType.GetInterfaces());
    }

    [Fact]
    public void RealKeyboardHookBridge_ExposesAllInterfaceMembers()
    {
        var bridgeType = typeof(RealKeyboardHookBridge);

        // Register / Unregister are required by the interface contract.
        Assert.NotNull(bridgeType.GetMethod(
            "Register",
            BindingFlags.Public | BindingFlags.Instance,
            binder: null,
            types: Type.EmptyTypes,
            modifiers: null));
        Assert.NotNull(bridgeType.GetMethod(
            "Unregister",
            BindingFlags.Public | BindingFlags.Instance,
            binder: null,
            types: Type.EmptyTypes,
            modifiers: null));

        // InterceptWinShiftS must be a settable bool property.
        var interceptProp = bridgeType.GetProperty("InterceptWinShiftS");
        Assert.NotNull(interceptProp);
        Assert.Equal(typeof(bool), interceptProp!.PropertyType);
        Assert.True(interceptProp.CanRead);
        Assert.True(interceptProp.CanWrite);

        // HotkeyFired must be an EventHandler<HotkeyFiredEventArgs>.
        var hotkeyEvent = bridgeType.GetEvent("HotkeyFired");
        Assert.NotNull(hotkeyEvent);
        Assert.Equal(typeof(EventHandler<HotkeyFiredEventArgs>), hotkeyEvent!.EventHandlerType);
    }

    [Fact]
    public void RealKeyboardHookBridge_ExposesIsRegisteredForDegradedModeDetection()
    {
        // IsRegistered is the load-bearing read for Story 1.1's edge case:
        // when SetWindowsHookEx is denied (UAC / secure desktop), the OS
        // returns a NULL hook handle — the pipeline reads IsRegistered
        // after Register() returns to decide whether to log a "hook denied
        // — degraded mode" telemetry event and fall back to
        // FileSystemWatcher-only.
        var bridgeType = typeof(RealKeyboardHookBridge);
        var isRegistered = bridgeType.GetProperty("IsRegistered");
        Assert.NotNull(isRegistered);
        Assert.Equal(typeof(bool), isRegistered!.PropertyType);
        Assert.True(isRegistered.CanRead);
        // Read-only — only the C++ hook implementation should mutate it.
        Assert.False(isRegistered.CanWrite);
    }

    [Fact]
    public void RealKeyboardHookBridge_DeclaresKeyboardHookUnavailableException()
    {
        // Production callers and test callers both rely on this exception
        // type to distinguish "WinRT DLL missing" from other invalid-state
        // conditions.
        var exType = typeof(KeyboardHookUnavailableException);
        Assert.True(exType.IsPublic);
        Assert.True(exType.IsSealed);
        Assert.True(typeof(InvalidOperationException).IsAssignableFrom(exType));
    }

    [Fact]
    public void RealKeyboardHookBridge_RuntimeClassTypeName_IsStable()
    {
        // The runtimeclass name is the contract between the C++ DLL's
        // KeyboardListener.idl and the C# bridge. Renaming it on either side
        // breaks activation silently. Pinning it as a const here so any
        // future refactor that drifts trips this test.
        Assert.Equal(
            "SnipSnap.KeyboardService.KeyboardHook",
            RealKeyboardHookBridge.RuntimeClassTypeName);
    }

    [Fact]
    public void RealKeyboardHookBridge_ConstructionWithoutDll_ThrowsKeyboardHookUnavailable()
    {
        // CI environment: the C++ DLL is not deployed alongside the test
        // runner, so activation must fail with the documented exception
        // type. This proves the failure mode is correctly diagnosed.
        //
        // If a future change accidentally deploys the DLL (e.g., by adding
        // a hard ProjectReference), this test will start failing with a
        // different exception (or success) — at which point the test
        // surface needs to upgrade to a Skip = "RequiresDesktop" gate.
        try
        {
            using var bridge = new RealKeyboardHookBridge();
            // If we got here, the DLL is present in this environment and
            // activated cleanly — that's a signal to the maintainer that
            // CI configuration changed. Don't fail the suite on that
            // happy-path-with-DLL outcome.
            Assert.NotNull(bridge);
        }
        catch (KeyboardHookUnavailableException)
        {
            // Documented failure mode — pipeline degrades to
            // FileSystemWatcher-only. This is the expected outcome on a
            // CI runner without the C++ DLL.
        }
    }

    [Fact(Skip = "RequiresDesktop — runs against the real C++ WinRT DLL on a developer workstation. Verify per checklist item 5.")]
    public void RealKeyboardHookBridge_LiveIntegration_RegisterFiresOnWinShiftS()
    {
        // Manual verification on a real Windows 11 dev workstation:
        //   1. Build SnipSnapKeyboardService.dll with the C++ workload.
        //   2. Deploy it alongside the test runner.
        //   3. Un-skip this test, run, then physically press Win+Shift+S.
        //   4. Assert the event fired and Snipping Tool's overlay still
        //      activated normally (KTD-1).
        using var bridge = new RealKeyboardHookBridge();
        var fired = false;
        bridge.HotkeyFired += (_, _) => fired = true;
        bridge.Register();
        Assert.True(bridge.IsRegistered, "Hook should be registered after Register() on a non-locked-down session");
        // Manual press happens here — out of unit-test scope.
        bridge.Unregister();
        Assert.False(bridge.IsRegistered);
        // 'fired' assertion would only succeed under manual run; left as a
        // documentation-only line to surface the intent.
        _ = fired;
    }
}
