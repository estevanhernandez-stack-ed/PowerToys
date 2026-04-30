// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
//
// Production IKeyboardHookBridge that wraps the WinRT runtimeclass produced
// by SnipSnapKeyboardService.dll (item 5's C++ DLL — see
// src/SnipSnapKeyboardService/KeyboardListener.idl). Per spec.md SS-1.1 +
// KTD-1 + KTD-4.
//
// Why reflection instead of a direct CsWinRT projection reference?
//
// Adding a <ProjectReference> from SnipSnap.Capture to SnipSnapKeyboardService.vcxproj
// with CsWinRT codegen turned on would be the byte-cleanest answer, but it
// chains every consumer (and every CI runner that doesn't have the C++
// workload installed) into needing the C++/WinRT toolchain. SnipSnap.Capture
// must build green on a pure .NET SDK runner so the unit tests stay fast and
// the orchestration path stays test-only. Reflection over the WinRT
// runtimeclass keeps the .NET csproj surface zero-dependency on the C++ DLL
// at compile time; the type is loaded at runtime via Type.GetType + WinRT's
// COM activation when the DLL is present, and a clean exception fires when
// it isn't (which the pipeline's hook-denied-degraded-mode path already
// expects per Story 1.1 edge case).
//
// v0.2 candidate: factor a SnipSnap.Capture.WinRT csproj that takes the
// CsWinRT projection reference, ship that as a separate assembly, and let
// SnipSnap.Capture stay byte-identical to the PowerToys-PR shape.
using System;
using System.Reflection;

namespace SnipSnap.Capture;

/// <summary>
/// Production <see cref="IKeyboardHookBridge"/> that consumes the WinRT
/// <c>SnipSnap.KeyboardService.KeyboardHook</c> runtimeclass from
/// <c>SnipSnapKeyboardService.dll</c>. The runtimeclass is loaded via
/// reflection (see file header for rationale).
/// <para>
/// Construction will throw <see cref="KeyboardHookUnavailableException"/>
/// when:
/// </para>
/// <list type="bullet">
///   <item>The C++ DLL is not deployed alongside the executable (e.g.,
///   running unit tests without the build artifact).</item>
///   <item>The runtime is not Windows (the hook is Win32-only).</item>
///   <item>The CsWinRT activation factory fails to resolve the
///   runtimeclass.</item>
/// </list>
/// <para>
/// The pipeline's expected behavior is to fall back to
/// <see cref="TestKeyboardHookBridge"/> (in-process tests) or to log the
/// failure and degrade to FileSystemWatcher-only mode (production —
/// Story 1.1 edge case for UAC / secure-desktop denial).
/// </para>
/// </summary>
public sealed class RealKeyboardHookBridge : IKeyboardHookBridge, IDisposable
{
    /// <summary>
    /// The WinRT runtimeclass type name that <c>cppwinrt.exe</c> emits from
    /// <c>KeyboardListener.idl</c>. Kept as a string so this assembly does
    /// not take a hard reference on the C++ DLL's projection.
    /// </summary>
    public const string RuntimeClassTypeName = "SnipSnap.KeyboardService.KeyboardHook";

    private readonly object _hook;
    private readonly EventInfo _hotkeyFiredEvent;
    private readonly Delegate _hotkeyFiredHandler;
    private readonly MethodInfo _registerMethod;
    private readonly MethodInfo _unregisterMethod;
    private readonly PropertyInfo _interceptProperty;
    private readonly PropertyInfo _isRegisteredProperty;
    private bool _disposed;

    /// <summary>
    /// Activates the WinRT <c>KeyboardHook</c> runtimeclass and wires its
    /// <c>HotkeyFired</c> event onto this bridge's <see cref="HotkeyFired"/>.
    /// </summary>
    /// <exception cref="KeyboardHookUnavailableException">
    /// Thrown when the WinRT runtimeclass cannot be resolved (DLL not deployed,
    /// non-Windows runtime, activation factory failure).
    /// </exception>
    public RealKeyboardHookBridge()
    {
        Type? runtimeClass;
        try
        {
            runtimeClass = Type.GetType($"{RuntimeClassTypeName}, SnipSnapKeyboardService", throwOnError: false)
                           ?? Type.GetType(RuntimeClassTypeName, throwOnError: false);
        }
        catch (Exception ex)
        {
            throw new KeyboardHookUnavailableException(
                "Failed to resolve SnipSnap.KeyboardService.KeyboardHook. The C++ DLL "
                + "(SnipSnapKeyboardService.dll, item 5) must be deployed alongside the executable.",
                ex);
        }

        if (runtimeClass == null)
        {
            throw new KeyboardHookUnavailableException(
                "SnipSnap.KeyboardService.KeyboardHook runtimeclass not found. The C++ DLL "
                + "(SnipSnapKeyboardService.dll, item 5) must be deployed alongside the executable.");
        }

        try
        {
            _hook = Activator.CreateInstance(runtimeClass)
                    ?? throw new KeyboardHookUnavailableException("WinRT activation returned null for KeyboardHook.");
        }
        catch (KeyboardHookUnavailableException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new KeyboardHookUnavailableException(
                "WinRT activation of KeyboardHook failed. Verify SnipSnapKeyboardService.dll is "
                + "deployed alongside the host executable.",
                ex);
        }

        _registerMethod = runtimeClass.GetMethod("Register", Type.EmptyTypes)
            ?? throw new KeyboardHookUnavailableException("KeyboardHook.Register() not found on the runtimeclass.");
        _unregisterMethod = runtimeClass.GetMethod("Unregister", Type.EmptyTypes)
            ?? throw new KeyboardHookUnavailableException("KeyboardHook.Unregister() not found on the runtimeclass.");
        _interceptProperty = runtimeClass.GetProperty("InterceptWinShiftS")
            ?? throw new KeyboardHookUnavailableException("KeyboardHook.InterceptWinShiftS not found on the runtimeclass.");
        _isRegisteredProperty = runtimeClass.GetProperty("IsRegistered")
            ?? throw new KeyboardHookUnavailableException("KeyboardHook.IsRegistered not found on the runtimeclass.");
        _hotkeyFiredEvent = runtimeClass.GetEvent("HotkeyFired")
            ?? throw new KeyboardHookUnavailableException("KeyboardHook.HotkeyFired event not found on the runtimeclass.");

        // The WinRT event signature is TypedEventHandler<KeyboardHook, IInspectable>
        // which projects to .NET as a delegate taking (object sender, object args).
        // We adapt to our IKeyboardHookBridge surface by capturing the timestamp
        // at the moment of dispatch (the WinRT side fires synchronously per
        // SS-1.1 — there's no projected payload yet).
        var handlerType = _hotkeyFiredEvent.EventHandlerType
            ?? throw new KeyboardHookUnavailableException("KeyboardHook.HotkeyFired event has no handler type.");
        _hotkeyFiredHandler = Delegate.CreateDelegate(handlerType, this, nameof(OnWinRTHotkeyFired));
        _hotkeyFiredEvent.AddEventHandler(_hook, _hotkeyFiredHandler);
    }

    /// <inheritdoc />
    public event EventHandler<HotkeyFiredEventArgs>? HotkeyFired;

    /// <inheritdoc />
    public bool InterceptWinShiftS
    {
        get => (bool)(_interceptProperty.GetValue(_hook) ?? true);
        set => _interceptProperty.SetValue(_hook, value);
    }

    /// <summary>
    /// True iff the underlying WinRT hook reports it is currently installed.
    /// When false after <see cref="Register"/> returns, the OS denied the
    /// hook (UAC / secure-desktop) and the pipeline must degrade to
    /// FileSystemWatcher-only mode (Story 1.1 edge case).
    /// </summary>
    public bool IsRegistered => (bool)(_isRegisteredProperty.GetValue(_hook) ?? false);

    /// <inheritdoc />
    public void Register()
    {
        ThrowIfDisposed();
        _registerMethod.Invoke(_hook, null);
    }

    /// <inheritdoc />
    public void Unregister()
    {
        if (_disposed)
        {
            return;
        }

        _unregisterMethod.Invoke(_hook, null);
    }

    /// <summary>
    /// Adapter that the reflection layer routes the WinRT
    /// <c>TypedEventHandler&lt;KeyboardHook, IInspectable&gt;</c> through.
    /// Captures the wall-clock timestamp at dispatch and forwards onto the
    /// .NET <see cref="HotkeyFired"/> event. The signature matches the
    /// projected delegate shape <c>(object sender, object args)</c>.
    /// </summary>
    private void OnWinRTHotkeyFired(object sender, object args)
    {
        // Capture the timestamp on the hook thread — Story 1.1's 5ms budget
        // covers the entire dispatch including this allocation.
        HotkeyFired?.Invoke(this, new HotkeyFiredEventArgs(DateTimeOffset.UtcNow));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            _hotkeyFiredEvent.RemoveEventHandler(_hook, _hotkeyFiredHandler);
        }
        catch
        {
            // Removing an event handler from a disposed WinRT object can
            // throw; we don't care — Dispose must never fault.
        }

        try
        {
            _unregisterMethod.Invoke(_hook, null);
        }
        catch
        {
            // Same as above.
        }

        if (_hook is IDisposable disposable)
        {
            disposable.Dispose();
        }

        _disposed = true;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}

/// <summary>
/// Thrown when <see cref="RealKeyboardHookBridge"/> cannot activate the WinRT
/// runtimeclass. Production callers should catch this and fall back to
/// FileSystemWatcher-only mode (Story 1.1 edge case); test callers should
/// switch to <see cref="TestKeyboardHookBridge"/> instead.
/// </summary>
public sealed class KeyboardHookUnavailableException : InvalidOperationException
{
    public KeyboardHookUnavailableException(string message)
        : base(message)
    {
    }

    public KeyboardHookUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
