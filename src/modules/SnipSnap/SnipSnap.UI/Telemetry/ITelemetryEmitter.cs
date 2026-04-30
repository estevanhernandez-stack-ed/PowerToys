// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-4. Real telemetry surface — five canonical
// event classes plus a diagnostic shortcut for degraded-mode events. Emitters
// MUST never throw or block the caller (capture path is on the hook callback;
// even one slow emit corrupts hotkey latency). PRD invariant 2 enforced by CI
// grep over this folder.
namespace SnipSnap.UI.Telemetry;

/// <summary>
/// User-feedback kinds emitted by Preview-page per-row buttons + the
/// standalone tray's pause toggle. Materialized inside
/// <see cref="UserFeedbackEvent.Kind"/> as a string discriminator.
/// </summary>
public enum UserFeedbackKind
{
    /// <summary>The user flagged this row as over-redacted (false positive).</summary>
    OverRedacted,

    /// <summary>The user flagged this row as containing PII that should
    /// have been redacted (false negative).</summary>
    ShouldHaveBeenRedacted,

    /// <summary>The user paused the capture pipeline (tray toggle).</summary>
    CapturePaused,

    /// <summary>The user resumed the capture pipeline (tray toggle).</summary>
    CaptureResumed,
}

/// <summary>
/// Telemetry sink consumed by every component that needs to emit a v0.1
/// canonical event. All implementations are non-throwing — a write failure
/// is silently dropped (telemetry is observability, not load-bearing for the
/// capture path). The <see cref="JsonLineTelemetryEmitter"/> is the production
/// implementation; <see cref="StubTelemetryEmitter"/> is the test double.
/// </summary>
public interface ITelemetryEmitter
{
    /// <summary>Emit a rollup capture event (one per successful capture).</summary>
    void EmitSnipCaptured(SnipCapturedEvent evt);

    /// <summary>Emit a per-rule fire (one per rule per snip).</summary>
    void EmitRedactionRuleHit(RedactionRuleHitEvent evt);

    /// <summary>Emit a pipeline-failure event with the failure-mode bucket.</summary>
    void EmitPipelineFailure(PipelineFailureEvent evt);

    /// <summary>Emit a per-stage latency observation.</summary>
    void EmitLatency(LatencyEvent evt);

    /// <summary>Emit a user-feedback event (Preview button or tray toggle).</summary>
    void EmitUserFeedback(UserFeedbackEvent evt);

    /// <summary>
    /// Diagnostic shortcut for degraded-mode states (keyboard hook unavailable,
    /// settings load failure, etc). Surfaced via the same JSONL log under the
    /// synthetic event type <c>DegradedMode</c>.
    /// </summary>
    void EmitDegradedMode(string reason);
}
