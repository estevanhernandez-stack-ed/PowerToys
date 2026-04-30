// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per PRD invariant 4 (opt-out, not opt-in) — defaults pin to the Strict
// bundle on first run. Per Story 2.3 acceptance — well-known IDEs / shells /
// trusted system apps default to TrustMode so titles flow through unredacted.
using System.Collections.Generic;
using SnipSnap.Redaction;

namespace SnipSnap.UI.Settings;

/// <summary>
/// First-run defaults. Single source of truth so first-run install,
/// "reset to defaults" in the UI, and unit tests all read the same values.
/// </summary>
public static class UserSettingsDefaults
{
    /// <summary>Filename template per Story 1.2 acceptance #7.</summary>
    public const string FilenameTemplate = "{app} — {title} — {timestamp}.png";

    /// <summary>The seven well-known apps that default to TrustMode per
    /// Story 2.3 acceptance (modern IDEs, terminals, trusted file management).</summary>
    public static IReadOnlyList<AppOverride> WellKnownTrustModeApps { get; } = new AppOverride[]
    {
        new("Code.exe", null, OverrideKind.TrustMode),
        new("devenv.exe", null, OverrideKind.TrustMode),
        new("rider64.exe", null, OverrideKind.TrustMode),
        new("idea64.exe", null, OverrideKind.TrustMode),
        new("WindowsTerminal.exe", null, OverrideKind.TrustMode),
        new("powershell.exe", null, OverrideKind.TrustMode),
        new("pwsh.exe", null, OverrideKind.TrustMode),
        new("explorer.exe", null, OverrideKind.TrustMode),
        new("notepad.exe", null, OverrideKind.TrustMode),
    };

    /// <summary>Well-known credential apps that default to HighRedaction per
    /// PRD Story 2.3 — password managers replace title wholesale.</summary>
    public static IReadOnlyList<AppOverride> WellKnownHighRedactionApps { get; } = new AppOverride[]
    {
        new("1Password.exe", null, OverrideKind.HighRedaction),
        new("Bitwarden.exe", null, OverrideKind.HighRedaction),
        new("KeePass.exe", null, OverrideKind.HighRedaction),
        new("KeePassXC.exe", null, OverrideKind.HighRedaction),
    };

    /// <summary>Combined first-run override list.</summary>
    public static IReadOnlyList<AppOverride> AllDefaults
    {
        get
        {
            var combined = new List<AppOverride>(WellKnownTrustModeApps.Count + WellKnownHighRedactionApps.Count);
            combined.AddRange(WellKnownTrustModeApps);
            combined.AddRange(WellKnownHighRedactionApps);
            return combined;
        }
    }
}
