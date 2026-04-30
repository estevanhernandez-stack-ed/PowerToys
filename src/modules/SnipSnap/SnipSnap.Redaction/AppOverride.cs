// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-2.3 (Per-app overrides) and
// redaction-policy-spec.md > Per-app overrides — three kinds, override always
// wins over the bundle filter.
namespace SnipSnap.Redaction;

/// <summary>
/// Per-app override kind.
/// <list type="bullet">
///   <item><term>TrustMode</term><description>Title is trusted — Layer A skipped entirely.</description></item>
///   <item><term>HighRedaction</term><description>Title replaced wholesale with <c>&lt;{processName}&gt;</c>.</description></item>
///   <item><term>BrowserParse</term><description>Browser-specific title parsing (deferred to v0.2 / Story 6.3); v0.1 treats as TrustMode.</description></item>
/// </list>
/// </summary>
public enum OverrideKind
{
    TrustMode,
    HighRedaction,
    BrowserParse,
}

/// <summary>
/// Per-app override entry. <see cref="ProcessName"/> matching is case-insensitive
/// against the bare process name (<c>"Code.exe"</c>, NOT a full path).
/// <see cref="WindowClass"/> is an optional disambiguator — if non-null, BOTH
/// the process name and the window class must match for the override to apply.
/// </summary>
public sealed record AppOverride(
    string ProcessName,
    string? WindowClass,
    OverrideKind Kind);
