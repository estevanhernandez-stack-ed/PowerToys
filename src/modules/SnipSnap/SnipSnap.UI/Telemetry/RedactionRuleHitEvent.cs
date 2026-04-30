// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-4.1. Fires once per rule fire (one per snip
// per rule). Used to refine bundle composition over time per Story 2.5.
using System;

namespace SnipSnap.UI.Telemetry;

/// <summary>
/// Per-rule fire counter. RuleName is one of the canonical rule identifiers
/// (FINANCIAL_NUMBER, SSN_SHAPE, EMAIL_ADDRESS, PHONE_NUMBER, CURRENCY_AMOUNT,
/// INCOGNITO_MARKER, PASSWORD_MANAGER_CLASS) plus the synthetic
/// <c>pipeline_failure</c> / <c>pipeline_partial</c> markers.
/// </summary>
public sealed record RedactionRuleHitEvent(
    DateTimeOffset Timestamp,
    string RuleName,
    string AppBucket)
{
    /// <inheritdoc cref="SnipCapturedEvent.EventType"/>
    public string EventType => "RedactionRuleHit";
}
