// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Minimal telemetry hook for the capture pipeline. Per spec.md > Components
// > SS-4, the pipeline emits structured per-stage events so the UI's local
// JSONL log can record latency + rollup events. Kept local to SnipSnap.Capture
// so the lib stays free of UI dependencies (KTD-8: byte-identical between
// PowerToys and standalone paths). The UI host (item 6) supplies an adapter
// that translates these calls into the canonical UI-side event records.
//
// All emit calls are best-effort — the host adapter MUST never throw.
using System;
using System.Collections.Generic;

namespace SnipSnap.Capture;

/// <summary>
/// Capture-side telemetry hook. Implemented by an adapter in the UI host
/// that builds the canonical <c>SnipSnap.UI.Telemetry.*</c> records and
/// forwards them to <c>JsonLineTelemetryEmitter</c>.
/// </summary>
public interface IPipelineTelemetry
{
    /// <summary>
    /// Emit a per-stage latency observation. <paramref name="stage"/> is
    /// one of <c>"snapshot" | "redaction" | "xmp" | "rename"</c>.
    /// <paramref name="hookMode"/> is <c>"real"</c> or <c>"degraded"</c>.
    /// </summary>
    void EmitLatency(string stage, double durationMs, string hookMode);

    /// <summary>
    /// Emit the rollup capture event. <paramref name="rulesFired"/> carries
    /// rule names only — never title content (PRD invariant 2).
    /// </summary>
    void EmitSnipCaptured(
        string snipType,
        string processName,
        string bundleId,
        IReadOnlyList<string> rulesFired,
        bool titleRedacted,
        double totalLatencyMs);

    /// <summary>
    /// Emit a pipeline-failure event with the failure-mode bucket per
    /// spec.md > KTD-5 (A through E plus the item-8 F-powertoys-conflict-yield).
    /// </summary>
    void EmitPipelineFailure(string failureMode, string processName);

    /// <summary>
    /// Emit a per-rule fire (one per rule per snip).
    /// </summary>
    void EmitRedactionRuleHit(string ruleName, string processName);
}
