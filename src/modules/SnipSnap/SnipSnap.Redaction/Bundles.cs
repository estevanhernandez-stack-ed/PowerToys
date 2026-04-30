// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-2.2 (Bundle filter) and
// redaction-policy-spec.md > Default policy bundles. Three preset bundles
// (Strict / Balanced / Permissive) plus user Custom — see
// redaction-policy-spec.md for the rule subsets and their rationales.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace SnipSnap.Redaction;

/// <summary>
/// Identifier for one of the four bundle archetypes. Persisted in
/// <c>settings.json</c> per spec.md Data Model. Names are stable contracts —
/// don't rename without a v2 settings migration.
/// </summary>
public enum BundleId
{
    Strict,
    Balanced,
    Permissive,
    Custom,
}

/// <summary>
/// A redaction bundle — a snapshot of which Layer A rule names are active plus
/// any user-defined custom rules. Per redaction-policy-spec.md, the bundle is
/// per-machine, not per-snip — UX predictability beats per-snip tuning.
/// </summary>
public sealed class Bundle
{
    // Declared FIRST so static-field initialization order makes this set
    // available to the Strict/Balanced/Permissive property initializers below.
    private static readonly ImmutableHashSet<string> AllLayerARuleNames =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            LayerA.FinancialNumber,
            LayerA.SsnShape,
            LayerA.EmailAddress,
            LayerA.PhoneNumber,
            LayerA.CurrencyAmount,
            LayerA.IncognitoMarker,
            LayerA.PasswordManagerClass);

    private static readonly ImmutableHashSet<string> PermissiveRuleNames =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            LayerA.FinancialNumber,
            LayerA.SsnShape,
            LayerA.PasswordManagerClass,
            LayerA.IncognitoMarker);

    public required BundleId Id { get; init; }

    /// <summary>
    /// Layer A rule names active for this bundle. Compared via
    /// <see cref="StringComparer.Ordinal"/>; rule names are public constants
    /// on <see cref="LayerA"/>.
    /// </summary>
    public required ImmutableHashSet<string> ActiveRuleNames { get; init; }

    /// <summary>
    /// User-defined custom rules. Empty for non-Custom bundles.
    /// </summary>
    public required IReadOnlyList<UserRule> CustomRules { get; init; }

    /// <summary>
    /// Strict (default first run): all seven Layer A rule names active.
    /// Per redaction-policy-spec.md > Default policy bundles.
    /// </summary>
    public static Bundle Strict { get; } = new()
    {
        Id = BundleId.Strict,
        ActiveRuleNames = AllLayerARuleNames,
        CustomRules = Array.Empty<UserRule>(),
    };

    /// <summary>
    /// Balanced: same as Strict in v0.1 (Layer B added in v0.2; bundles
    /// diverge then per redaction-policy-spec.md "Strict and Balanced collapse
    /// to the same set in v0.1").
    /// </summary>
    public static Bundle Balanced { get; } = new()
    {
        Id = BundleId.Balanced,
        ActiveRuleNames = AllLayerARuleNames,
        CustomRules = Array.Empty<UserRule>(),
    };

    /// <summary>
    /// Permissive: only the unambiguous Layer A rules — financial numbers,
    /// SSN, password manager class, incognito marker. Everything else passes
    /// through. For users who deliberately accept the leak risk in exchange
    /// for richer filenames.
    /// </summary>
    public static Bundle Permissive { get; } = new()
    {
        Id = BundleId.Permissive,
        ActiveRuleNames = PermissiveRuleNames,
        CustomRules = Array.Empty<UserRule>(),
    };

    /// <summary>
    /// Build a Custom bundle — user-selected active rule names plus any
    /// user-defined regex rules. Rule-name validation against
    /// <see cref="LayerA.Rules"/> is the caller's responsibility (the
    /// settings UI surfaces this).
    /// </summary>
    public static Bundle Custom(
        IEnumerable<string> activeRuleNames,
        IReadOnlyList<UserRule> customRules)
    {
        return new Bundle
        {
            Id = BundleId.Custom,
            ActiveRuleNames = ImmutableHashSet.CreateRange(StringComparer.Ordinal, activeRuleNames),
            CustomRules = customRules,
        };
    }
}
