// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-4.1. Fires on Preview-page button presses
// AND on standalone-tray pause toggle. Kind is one of:
// "OverRedacted" | "ShouldHaveBeenRedacted" | "CapturePaused" | "CaptureResumed".
using System;

namespace SnipSnap.UI.Telemetry;

/// <summary>
/// User-feedback event. Captures the four explicit user signals the
/// redaction-policy team needs to refine bundle composition: per-row preview
/// feedback (over-redacted / should-have-been-redacted) plus capture-pause
/// state changes (pause / resume).
/// </summary>
public sealed record UserFeedbackEvent(
    DateTimeOffset Timestamp,
    string Kind)
{
    /// <inheritdoc cref="SnipCapturedEvent.EventType"/>
    public string EventType => "UserFeedback";
}
