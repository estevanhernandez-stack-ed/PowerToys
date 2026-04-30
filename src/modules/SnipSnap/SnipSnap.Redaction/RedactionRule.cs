// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-2.1 (Layer A pattern rules) and
// redaction-policy-spec.md > Rule taxonomy (Layer A).
using System.Text.RegularExpressions;

namespace SnipSnap.Redaction;

/// <summary>
/// A single Layer A redaction rule. <see cref="ReplaceWholeTitle"/> short-circuits
/// the remainder of the rule pass: when set, on first match the entire title is
/// substituted with <see cref="Replacement"/> (used by INCOGNITO_MARKER and
/// PASSWORD_MANAGER_CLASS — and by the per-app HighRedaction override).
/// </summary>
public sealed record RedactionRule(
    string Name,
    Regex Pattern,
    string Replacement = "[REDACTED]",
    bool ReplaceWholeTitle = false);

/// <summary>
/// User-supplied rule for the Custom bundle. Same shape as <see cref="RedactionRule"/>
/// — kept as a distinct type so authoring code can tell built-in rules apart from
/// user-typed rules at a glance.
/// </summary>
public sealed record UserRule(
    string Name,
    Regex Pattern,
    string Replacement,
    bool ReplaceWholeTitle);
