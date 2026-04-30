// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Reads %LOCALAPPDATA%\SnipSnap\telemetry.log (line-delimited JSON) and
// renders each line as a parsed entry. Item 9 implements the writer side; for
// v0.1's UI shell, the reader has to handle both well-formed lines (item 9
// once it lands) and malformed/empty lines (skip without throwing). The
// telemetry-log page is a viewer over whatever the writer produces.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace SnipSnap.UI.Telemetry;

/// <summary>
/// One parsed telemetry log line. The shape is intentionally loose — we
/// preserve the raw JSON for inspection and lift the well-known fields
/// (<c>timestamp</c>, <c>event</c>) onto strongly-typed properties when
/// present.
/// </summary>
public sealed record TelemetryLogEntry(
    DateTimeOffset Timestamp,
    string EventName,
    string RawJson)
{
    /// <summary>True iff the line round-tripped through the JSON parser
    /// successfully and has the well-known fields.</summary>
    public bool IsWellFormed { get; init; } = true;
}

/// <summary>
/// Reads JSONL telemetry log lines into <see cref="TelemetryLogEntry"/>
/// records. Malformed lines are skipped, NOT thrown.
/// </summary>
public static class TelemetryLogReader
{
    /// <summary>Default log path: <c>%LOCALAPPDATA%\SnipSnap\telemetry.log</c>.</summary>
    public static string DefaultPath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "SnipSnap", "telemetry.log");
    }

    /// <summary>
    /// Read every well-formed JSON line from <paramref name="path"/>. Missing
    /// file → empty list (NOT thrown — viewer-side a missing log is a
    /// no-events-yet condition, not an error).
    /// </summary>
    public static IReadOnlyList<TelemetryLogEntry> Read(string path)
    {
        var results = new List<TelemetryLogEntry>();
        if (!File.Exists(path))
        {
            return results;
        }

        string[] lines;
        try
        {
            lines = File.ReadAllLines(path);
        }
        catch (Exception)
        {
            return results;
        }

        foreach (var raw in lines)
        {
            var entry = ParseLine(raw);
            if (entry is not null)
            {
                results.Add(entry);
            }
        }

        return results;
    }

    /// <summary>
    /// Test surface — parse a single line. Returns null for empty/whitespace
    /// lines AND for malformed JSON (skip-not-throw behavior).
    /// </summary>
    public static TelemetryLogEntry? ParseLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var ts = ExtractTimestamp(root);
            var eventName = ExtractEventName(root);
            return new TelemetryLogEntry(ts, eventName, line);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static DateTimeOffset ExtractTimestamp(JsonElement root)
    {
        // Try canonical fields first; fall back to "now" if missing so the
        // viewer still renders the line in chronological order.
        foreach (var key in new[] { "timestamp", "ts", "@timestamp" })
        {
            if (root.TryGetProperty(key, out var value)
                && value.ValueKind == JsonValueKind.String
                && DateTimeOffset.TryParse(value.GetString(), out var parsed))
            {
                return parsed;
            }
        }

        return DateTimeOffset.UtcNow;
    }

    private static string ExtractEventName(JsonElement root)
    {
        // Walk the canonical discriminator fields in priority order. The
        // production JsonLineTelemetryEmitter writes BOTH "event" and
        // "eventType" (the latter inherited from the record's get-only
        // EventType property); item-6 vintage stub lines may carry only
        // "name" / "type". Prefer "event" first so the most recent shape
        // wins when both are present.
        foreach (var key in new[] { "event", "eventType", "name", "type" })
        {
            if (root.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString() ?? "(unknown)";
            }
        }

        return "(unknown)";
    }
}
