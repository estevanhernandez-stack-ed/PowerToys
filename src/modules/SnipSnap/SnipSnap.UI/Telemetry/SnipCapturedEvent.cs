// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-4.1. Fires once per successful capture as the
// rollup event for the capture pipeline. Pure record, no behavior — emission
// is the responsibility of <see cref="ITelemetryEmitter"/>. PRD invariant 2 —
// no field on this record may carry window-title content (the redacted title
// itself never leaves the device); RulesFired carries rule names only.
using System;

namespace SnipSnap.UI.Telemetry;

/// <summary>
/// Rollup event emitted on every successful capture. Mirrors the PowerOCR
/// per-event-class convention. Field-by-field rationale lives in
/// <c>docs/telemetry.md</c>.
/// </summary>
public sealed record SnipCapturedEvent(
    DateTimeOffset Timestamp,
    string SnipType,
    string AppBucket,
    string BundleId,
    string[] RulesFired,
    bool TitleRedacted,
    double LatencyMs)
{
    /// <summary>Discriminator value written to the JSONL log so readers can
    /// route per-event-class rendering.</summary>
    public string EventType => "SnipCaptured";
}
