// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-4.1 + PRD invariant 2. Process names that
// aren't on this hardcoded allowlist bucket as "other". Constraint exists
// because raw process names CAN leak Microsoft-365-SKU / Edge-channel info
// (per metadata-schema.md privacy notes) — the "other" bucket isolates that.
// Compare-by-OrdinalIgnoreCase since Win32 process names round-trip mixed-case.
using System;
using System.Collections.Generic;

namespace SnipSnap.UI.Telemetry;

/// <summary>
/// Constrains process-name surface for telemetry. The allowlist is intentionally
/// short — well-known apps where the bucket carries enough signal for redaction-
/// policy refinement (Story 2.5) without leaking SKU information. Everything
/// else falls into the <c>other</c> bucket.
/// </summary>
public static class AppBucketAllowlist
{
    /// <summary>Sentinel bucket value for process names not on the allowlist.</summary>
    public const string OtherBucket = "other";

    private static readonly HashSet<string> Wellknown = new(StringComparer.OrdinalIgnoreCase)
    {
        "outlook.exe",
        "chrome.exe",
        "msedge.exe",
        "firefox.exe",
        "code.exe",
        "devenv.exe",
        "WindowsTerminal.exe",
        "powershell.exe",
        "explorer.exe",
        "notepad.exe",
        "winword.exe",
        "excel.exe",
        "powerpnt.exe",
        "teams.exe",
        "slack.exe",
        "discord.exe",
        "spotify.exe",
        "1password.exe",
        "bitwarden.exe",
        "snipsnap.ui.exe",
        "snipsnap.standalone.exe",
    };

    /// <summary>
    /// Map a raw process name to its bucket. Allowed names round-trip
    /// lower-cased (so a same-bucket emit is byte-identical regardless of
    /// the OS-side casing); unknown names collapse to <see cref="OtherBucket"/>.
    /// Empty / null inputs collapse to <see cref="OtherBucket"/>.
    /// </summary>
    public static string Bucket(string? processName)
    {
        if (string.IsNullOrEmpty(processName))
        {
            return OtherBucket;
        }

        return Wellknown.Contains(processName) ? processName.ToLowerInvariant() : OtherBucket;
    }

    /// <summary>Read-only view of the allowlist for diagnostics / tests.</summary>
    public static IReadOnlyCollection<string> Wellknowns => Wellknown;
}
