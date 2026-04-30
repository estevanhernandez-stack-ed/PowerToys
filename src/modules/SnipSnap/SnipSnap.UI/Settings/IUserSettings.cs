// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-3.2 (Settings persistence) and Data Model.
// Mirrors PowerToys/PowerOCR/Settings/IUserSettings.cs in shape so a future
// PowerToys runner host can swap in its own backing store without changing
// the consumer surface.
using System.Collections.Generic;
using System.ComponentModel;
using SnipSnap.Redaction;

namespace SnipSnap.UI.Settings;

/// <summary>
/// Typed, INPC-friendly view over <c>%LOCALAPPDATA%\SnipSnap\settings.json</c>.
/// Every consumer (ViewModel, composition root) takes <see cref="IUserSettings"/>
/// rather than the concrete <see cref="UserSettings"/> so tests can swap in
/// a stub implementation that doesn't touch disk.
/// </summary>
public interface IUserSettings : INotifyPropertyChanged
{
    /// <summary>Schema version. Always <c>1</c> for v0.1.</summary>
    int SchemaVersion { get; }

    /// <summary>Master enable/disable for the capture pipeline.</summary>
    SettingItem<bool> Enabled { get; }

    /// <summary>Active redaction bundle.</summary>
    SettingItem<BundleId> RedactionBundle { get; }

    /// <summary>Filename template per Story 1.2 acceptance #7.</summary>
    SettingItem<string> FilenameTemplate { get; }

    /// <summary>Whether to honor Snipping Tool's configured save folder.</summary>
    SettingItem<bool> RespectSnippingToolFolder { get; }

    /// <summary>Whether the C++ low-level hook intercepts Win+Shift+S. Atomic
    /// toggle on the hook thread per item 5; no restart needed.</summary>
    SettingItem<bool> InterceptWinShiftS { get; }

    /// <summary>Local-only telemetry log enabled. PRD invariant 1 — there is
    /// no remote telemetry surface to disable; this gates only the local log.</summary>
    SettingItem<bool> TelemetryEnabled { get; }

    /// <summary>Hotkey activation shortcut (Win/Alt/Ctrl/Shift + key code).</summary>
    SettingItem<HotkeyDescriptor> ActivationShortcut { get; }

    /// <summary>Per-app overrides. Mutating the collection raises INPC.</summary>
    IList<AppOverride> PerAppOverrides { get; }

    /// <summary>User-defined custom rules (the Custom bundle's payload).</summary>
    IList<UserRule> CustomRules { get; }

    /// <summary>Persist to disk. Atomic write (temp file + File.Move).</summary>
    void Save();

    /// <summary>Reload from disk; reset to defaults if the file is missing or corrupt.</summary>
    void Reload();
}

/// <summary>
/// Hotkey descriptor matching the JSON shape that the C++ runner consumes
/// (<c>{ "win": true, "alt": false, "ctrl": false, "shift": true, "code": 83 }</c>).
/// Story 3.1 — the runner-side hotkey-conflict resolver reads the same shape.
/// </summary>
public sealed record HotkeyDescriptor(
    bool Win,
    bool Alt,
    bool Ctrl,
    bool Shift,
    int Code)
{
    /// <summary>Default Win+Shift+S (vk = 83).</summary>
    public static HotkeyDescriptor Default { get; } = new(Win: true, Alt: false, Ctrl: false, Shift: true, Code: 83);
}
