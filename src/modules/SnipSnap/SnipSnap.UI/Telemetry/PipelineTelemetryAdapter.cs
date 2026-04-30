// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Adapter from SnipSnap.Capture.IPipelineTelemetry → SnipSnap.UI.Telemetry's
// canonical event records. Lives in the UI csproj because it builds the
// strongly-typed UI-side records (SnipCapturedEvent et al.) which the
// JsonLineTelemetryEmitter persists. The capture lib stays free of UI deps —
// it knows about IPipelineTelemetry only.
using System;
using System.Collections.Generic;
using SnipSnap.Capture;

namespace SnipSnap.UI.Telemetry;

/// <summary>
/// Bridges <see cref="IPipelineTelemetry"/> emissions into the canonical
/// UI-side event records. Wraps an <see cref="ITelemetryEmitter"/> so the
/// pipeline can fire events without knowing about JSON serialization or
/// disk persistence. PRD invariant 2 — process names are bucketed via
/// <see cref="AppBucketAllowlist"/> before serialization.
/// </summary>
public sealed class PipelineTelemetryAdapter : IPipelineTelemetry
{
    private readonly ITelemetryEmitter _emitter;

    public PipelineTelemetryAdapter(ITelemetryEmitter emitter)
    {
        _emitter = emitter ?? throw new ArgumentNullException(nameof(emitter));
    }

    /// <inheritdoc/>
    public void EmitLatency(string stage, double durationMs, string hookMode)
    {
        _emitter.EmitLatency(new LatencyEvent(
            DateTimeOffset.UtcNow,
            stage ?? string.Empty,
            durationMs,
            hookMode ?? "real"));
    }

    /// <inheritdoc/>
    public void EmitSnipCaptured(
        string snipType,
        string processName,
        string bundleId,
        IReadOnlyList<string> rulesFired,
        bool titleRedacted,
        double totalLatencyMs)
    {
        var rulesArray = new string[rulesFired?.Count ?? 0];
        for (var i = 0; i < rulesArray.Length; i++)
        {
            rulesArray[i] = rulesFired![i] ?? string.Empty;
        }

        _emitter.EmitSnipCaptured(new SnipCapturedEvent(
            DateTimeOffset.UtcNow,
            snipType ?? "unknown",
            AppBucketAllowlist.Bucket(processName),
            bundleId ?? "Strict",
            rulesArray,
            titleRedacted,
            totalLatencyMs));
    }

    /// <inheritdoc/>
    public void EmitPipelineFailure(string failureMode, string processName)
    {
        _emitter.EmitPipelineFailure(new PipelineFailureEvent(
            DateTimeOffset.UtcNow,
            failureMode ?? "unknown",
            AppBucketAllowlist.Bucket(processName)));
    }

    /// <inheritdoc/>
    public void EmitRedactionRuleHit(string ruleName, string processName)
    {
        _emitter.EmitRedactionRuleHit(new RedactionRuleHitEvent(
            DateTimeOffset.UtcNow,
            ruleName ?? string.Empty,
            AppBucketAllowlist.Bucket(processName)));
    }
}
