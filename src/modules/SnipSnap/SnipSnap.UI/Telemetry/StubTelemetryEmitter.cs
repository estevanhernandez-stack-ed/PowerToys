// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Test double for ITelemetryEmitter. Mirrors the production
// JsonLineTelemetryEmitter's surface but writes to Debug + an in-memory
// list. Used by unit tests that need to assert emit shape without touching
// disk. Production code uses JsonLineTelemetryEmitter.
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace SnipSnap.UI.Telemetry;

/// <summary>
/// In-memory <see cref="ITelemetryEmitter"/> for tests. Records every emit as
/// a string entry plus the typed event for stronger assertions.
/// </summary>
public sealed class StubTelemetryEmitter : ITelemetryEmitter
{
    private readonly List<string> _entries = new();
    private readonly List<object> _typedEvents = new();
    private readonly object _lock = new();

    /// <summary>Test surface — defensive copy of the emit log.</summary>
    public IReadOnlyList<string> Entries
    {
        get
        {
            lock (_lock)
            {
                return _entries.ToArray();
            }
        }
    }

    /// <summary>Test surface — defensive copy of the typed-event log.</summary>
    public IReadOnlyList<object> TypedEvents
    {
        get
        {
            lock (_lock)
            {
                return _typedEvents.ToArray();
            }
        }
    }

    /// <inheritdoc/>
    public void EmitSnipCaptured(SnipCapturedEvent evt) => Record($"SnipCaptured: snipType={evt.SnipType} appBucket={evt.AppBucket} bundleId={evt.BundleId}", evt);

    /// <inheritdoc/>
    public void EmitRedactionRuleHit(RedactionRuleHitEvent evt) => Record($"RedactionRuleHit: rule={evt.RuleName} appBucket={evt.AppBucket}", evt);

    /// <inheritdoc/>
    public void EmitPipelineFailure(PipelineFailureEvent evt) => Record($"PipelineFailure: mode={evt.FailureMode} appBucket={evt.AppBucket}", evt);

    /// <inheritdoc/>
    public void EmitLatency(LatencyEvent evt) => Record($"Latency: stage={evt.Stage} ms={evt.DurationMs} hookMode={evt.HookMode}", evt);

    /// <inheritdoc/>
    public void EmitUserFeedback(UserFeedbackEvent evt) => Record($"UserFeedback: kind={evt.Kind}", evt);

    /// <inheritdoc/>
    public void EmitDegradedMode(string reason) => Record($"DegradedMode: {reason}", reason);

    private void Record(string entry, object payload)
    {
        var stamped = $"[telemetry-stub] {entry} @ {DateTimeOffset.UtcNow:O}";
        Debug.WriteLine(stamped);
        lock (_lock)
        {
            _entries.Add(stamped);
            _typedEvents.Add(payload);
        }
    }
}
