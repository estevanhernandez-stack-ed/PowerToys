// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-1.3. Settings-driven configuration shape for
// the orchestration pipeline. Item 6 (the WPF UI) marshals between
// %LOCALAPPDATA%\SnipSnap\settings.json and this options record.
using System;

namespace SnipSnap.Capture;

/// <summary>
/// Configuration for the orchestration pipeline. Defaults match spec.md
/// SS-1.3 (30s context TTL, 0.5s settle delay) and Story 1.2 (default
/// filename template).
/// </summary>
public sealed record ScreenshotPipelineOptions
{
    /// <summary>Folder watched for new PNGs (Story 1.2 acceptance #7).
    /// Settings UI exposes the override; default is
    /// <c>%USERPROFILE%\Pictures\Screenshots</c>.</summary>
    public required string ScreenshotsFolder { get; init; }

    /// <summary>How long a captured CaptureContext stays valid in the ring
    /// buffer before being evicted. Spec default 30s.</summary>
    public TimeSpan ContextTtl { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>How long the pipeline waits after FileSystemWatcher.Created
    /// before processing the file. Spec default 0.5s — long enough for
    /// Snipping Tool to finish writing.</summary>
    public TimeSpan WriteSettleDelay { get; init; } = TimeSpan.FromMilliseconds(500);

    /// <summary>Filename template per Story 1.2 acceptance #7.</summary>
    public string FilenameTemplate { get; init; } = FilenameDeriver.DefaultTemplate;

    /// <summary>captureTool identifier embedded in metadata. Per spec.md
    /// metadata-schema.md.</summary>
    public string CaptureToolVersion { get; init; } = "snipsnap@0.1.0";
}
