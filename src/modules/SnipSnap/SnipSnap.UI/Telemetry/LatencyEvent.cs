// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-4.1. Per-stage latency. Stage values:
// "snapshot" | "redaction" | "xmp" | "rename". HookMode reflects the bridge
// posture at emit time ("real" — Win32 LL hook active; "degraded" —
// FileSystemWatcher-only fallback). The two profiles are NOT comparable; the
// stage costs differ materially.
using System;

namespace SnipSnap.UI.Telemetry;

/// <summary>
/// Per-stage latency observation. Buckets are not pre-aggregated on the
/// emitter side; the local-log viewer can derive histograms client-side.
/// </summary>
public sealed record LatencyEvent(
    DateTimeOffset Timestamp,
    string Stage,
    double DurationMs,
    string HookMode)
{
    /// <inheritdoc cref="SnipCapturedEvent.EventType"/>
    public string EventType => "Latency";
}
