// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-4.1. Fires on any pipeline degradation.
// FailureMode buckets are defined in spec.md > KTD-5 (A through E) plus the
// item-8 PowerToys-conflict-yield bucket "F-powertoys-conflict-yield".
using System;

namespace SnipSnap.UI.Telemetry;

/// <summary>
/// Pipeline failure event. FailureMode buckets:
/// <list type="bullet">
///   <item>A — snapshot threw / no foreground window</item>
///   <item>B — XMP / JSON serialize failure</item>
///   <item>C — filename derivation / atomic rename failure</item>
///   <item>D — redaction pipeline panicked (fail-closed catch-all)</item>
///   <item>E — hotkey fired but no context found / FSW orphan</item>
///   <item>F-powertoys-conflict-yield — standalone yielded to PowerToys (item 8)</item>
/// </list>
/// </summary>
public sealed record PipelineFailureEvent(
    DateTimeOffset Timestamp,
    string FailureMode,
    string AppBucket)
{
    /// <inheritdoc cref="SnipCapturedEvent.EventType"/>
    public string EventType => "PipelineFailure";
}
