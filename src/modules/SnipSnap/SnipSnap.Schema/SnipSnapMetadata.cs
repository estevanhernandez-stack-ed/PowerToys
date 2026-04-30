// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Frozen v1 schema records per metadata-schema.md. Init-only on every property
// — see PRD invariant 6 (schema is contract). v2+ is additive only; v1 fields
// never change shape.
using System;
using System.Collections.Generic;

namespace SnipSnap.Schema;

/// <summary>
/// Snip type per metadata-schema.md. <see cref="Unknown"/> is reserved for the
/// SS-1.4 ambiguous-detection case (fires `pipeline_partial`); never written
/// as a schema-conforming v1 value but used as an in-memory sentinel.
/// </summary>
public enum SnipType
{
    Region,
    Window,
    Fullscreen,
    Unknown,
}

public sealed record SnipSnapMetadata
{
    /// <summary>v1 schema namespace URI. Source of truth for the XMP `xmlns:snip` attribute.</summary>
    public const string SchemaNamespace = "https://snipsnap.dev/xmp/1.0/";

    /// <summary>Frozen at "1.0" for all v0.1 captures. Bumped only on additive v2.</summary>
    public const string SchemaVersionConst = "1.0";

    /// <summary>Default capture-tool identifier for v0.1.</summary>
    public const string CaptureToolDefault = "snipsnap@0.1.0";

    public required string SchemaVersion { get; init; }

    public required DateTimeOffset CapturedAt { get; init; }

    public required string CaptureTool { get; init; }

    public required SnipType SnipType { get; init; }

    public required AppRecord App { get; init; }

    public required WindowRecord Window { get; init; }

    public SourceRecord? Source { get; init; }

    public required MonitorRecord Monitor { get; init; }
}

public sealed record AppRecord
{
    public required string ProcessName { get; init; }

    public required string ProcessPath { get; init; }

    public string? WindowClass { get; init; }
}

public sealed record WindowRecord
{
    public required string Title { get; init; }

    public required bool TitleRedacted { get; init; }

    public required IReadOnlyList<string> RedactionRulesFired { get; init; }
}

public sealed record SourceRecord
{
    public string? UrlOrigin { get; init; }
}

public sealed record MonitorRecord
{
    public required int Index { get; init; }

    public required double DpiScale { get; init; }

    public required string Geometry { get; init; }
}
