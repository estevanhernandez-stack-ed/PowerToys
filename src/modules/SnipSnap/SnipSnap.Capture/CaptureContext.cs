// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Data Model. The capture-time context shape is the data the
// foreground snapshotter (SS-1.2) hands to the FileSystemWatcher pipeline
// (SS-1.3). RawTitle is the only PII-bearing field — see PRD invariant 5.
using System;
using SnipSnap.Schema;

namespace SnipSnap.Capture;

/// <summary>
/// Foreground-window snapshot used to attach metadata to a Snipping Tool
/// capture. Lives in volatile memory only; never persisted (PRD invariant 5).
/// <para>
/// <see cref="RawTitle"/> is pre-redaction and may contain PII. It exists in
/// memory for ≤ <c>ContextTtl</c> seconds (default 30) until matched to a
/// written PNG by <see cref="ScreenshotPipeline"/>. The pipeline runs
/// <see cref="SnipSnap.Redaction.RedactionPipeline"/> over it before any
/// derivative (filename, XMP, JSON projection) touches disk.
/// </para>
/// </summary>
public sealed record CaptureContext(
    DateTimeOffset CapturedAt,
    string ProcessName,
    string ProcessPath,
    string? WindowClass,
    string RawTitle,
    int MonitorIndex,
    double MonitorDpiScale,
    string MonitorGeometry,
    SnipType SnipType);
