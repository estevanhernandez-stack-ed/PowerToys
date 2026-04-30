// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-4.2. Real on-disk telemetry emitter — JSONL
// to %LOCALAPPDATA%\SnipSnap\telemetry.log with rotation at 10MB. Two
// load-bearing invariants:
//   1. Never throw — telemetry must not corrupt the capture path. Every emit
//      catches all exceptions and drops the event silently.
//   2. Never block — emits are short-lived, synchronously serialized under a
//      single lock. The lock contention bound is "≤1 emit at a time," which is
//      fine because each emit is microseconds (no fsync, no flush).
//
// The settings-driven enable toggle is checked PER CALL via the Func<bool>
// captured at ctor time. That gives the consumer one source of truth (the
// IUserSettings.TelemetryEnabled SettingItem) without dragging the settings
// type into this assembly's interface surface.
//
// PRD invariant 2 — none of the event classes (SnipCapturedEvent et al.) carry
// title/url/image data. CI grep over this folder enforces. The serializer
// here uses System.Text.Json with camelCase + WriteIndented=false so the
// JSONL line shape is grep-able and stable.
using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;

namespace SnipSnap.UI.Telemetry;

/// <summary>
/// On-disk JSONL telemetry emitter. Default log path:
/// <c>%LOCALAPPDATA%\SnipSnap\telemetry.log</c>. Rotation: at 10MB the active
/// log moves to <c>telemetry.log.old</c>; a new active log starts fresh.
/// Older <c>.old</c> files are overwritten on each rotation (single-generation
/// retention — sufficient for v0.1's local-only debug use case).
/// </summary>
public sealed class JsonLineTelemetryEmitter : ITelemetryEmitter, IDisposable
{
    /// <summary>Default rotation threshold per spec.md SS-4.2 — 10 MB.</summary>
    public const long DefaultRotationThresholdBytes = 10L * 1024L * 1024L;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase),
        },
    };

    private readonly string _logPath;
    private readonly string _rolloverPath;
    private readonly long _rotationThresholdBytes;
    private readonly object _writeLock = new();
    private readonly Func<bool> _isEnabled;
    private bool _disposed;

    /// <summary>
    /// Construct an emitter writing to the default path
    /// (<c>%LOCALAPPDATA%\SnipSnap\telemetry.log</c>) with the default 10MB
    /// rotation threshold. <paramref name="isEnabled"/> is checked per-emit so
    /// the user can toggle telemetry from the settings page without a restart.
    /// </summary>
    public JsonLineTelemetryEmitter(Func<bool> isEnabled)
        : this(DefaultLogPath(), isEnabled, DefaultRotationThresholdBytes)
    {
    }

    /// <summary>
    /// Construct an emitter with explicit log path + enable gate. Used by
    /// unit tests for tempdir-scoped emit verification.
    /// </summary>
    public JsonLineTelemetryEmitter(string logPath, Func<bool> isEnabled, long rotationThresholdBytes = DefaultRotationThresholdBytes)
    {
        _logPath = logPath ?? throw new ArgumentNullException(nameof(logPath));
        _rolloverPath = logPath + ".old";
        _isEnabled = isEnabled ?? throw new ArgumentNullException(nameof(isEnabled));
        _rotationThresholdBytes = rotationThresholdBytes <= 0
            ? DefaultRotationThresholdBytes
            : rotationThresholdBytes;

        // Ensure the parent directory exists so the first emit can write.
        // Failure here is non-fatal — emits still try-catch on every call.
        try
        {
            var dir = Path.GetDirectoryName(_logPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }
        catch
        {
            // Defer to per-emit failure handling.
        }
    }

    /// <summary>The configured log path (test surface).</summary>
    public string LogPath => _logPath;

    /// <summary>The rollover path (test surface).</summary>
    public string RolloverPath => _rolloverPath;

    /// <summary>Default log path: <c>%LOCALAPPDATA%\SnipSnap\telemetry.log</c>.</summary>
    public static string DefaultLogPath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "SnipSnap", "telemetry.log");
    }

    /// <inheritdoc/>
    public void EmitSnipCaptured(SnipCapturedEvent evt) => EmitInternal(evt, evt?.EventType);

    /// <inheritdoc/>
    public void EmitRedactionRuleHit(RedactionRuleHitEvent evt) => EmitInternal(evt, evt?.EventType);

    /// <inheritdoc/>
    public void EmitPipelineFailure(PipelineFailureEvent evt) => EmitInternal(evt, evt?.EventType);

    /// <inheritdoc/>
    public void EmitLatency(LatencyEvent evt) => EmitInternal(evt, evt?.EventType);

    /// <inheritdoc/>
    public void EmitUserFeedback(UserFeedbackEvent evt) => EmitInternal(evt, evt?.EventType);

    /// <inheritdoc/>
    public void EmitDegradedMode(string reason)
    {
        // Synthetic event type — no record class. Build the JSON node inline
        // so the log line shape matches the canonical events.
        if (!_isEnabled()) return;
        try
        {
            var node = new JsonObject
            {
                ["timestamp"] = DateTimeOffset.UtcNow.ToString("O"),
                ["event"] = "DegradedMode",
                ["eventType"] = "DegradedMode",
                ["reason"] = reason ?? string.Empty,
            };
            WriteLineLocked(node.ToJsonString(JsonOpts));
        }
        catch
        {
            // Telemetry must never throw or block. Drop the event silently.
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // No persistent file handle to release — every emit opens, appends,
        // closes. Just gate further emits.
        _disposed = true;
    }

    private void EmitInternal<TEvent>(TEvent evt, string? eventType)
        where TEvent : class
    {
        if (_disposed || evt is null) return;
        if (!_isEnabled()) return;

        try
        {
            // Serialize to a JSON object node so we can append the
            // discriminator field without forcing every record to inline it
            // as a settable property (records are immutable). The node also
            // gives us a stable canonical "event" alias for log readers.
            var serialized = JsonSerializer.SerializeToNode(evt, JsonOpts);
            if (serialized is not JsonObject obj)
            {
                return;
            }

            // The record's EventType is read-only and serializes via the
            // get-only property. Mirror it onto the canonical "event" field
            // for log-reader compatibility (TelemetryLogReader walks "event"
            // first per item 6's contract).
            if (!obj.ContainsKey("event") && !string.IsNullOrEmpty(eventType))
            {
                obj["event"] = eventType;
            }

            WriteLineLocked(obj.ToJsonString(JsonOpts));
        }
        catch
        {
            // Telemetry must never throw or block. Drop the event silently.
        }
    }

    private void WriteLineLocked(string line)
    {
        lock (_writeLock)
        {
            try
            {
                MaybeRotate();
                File.AppendAllText(_logPath, line + Environment.NewLine);
            }
            catch
            {
                // Swallowed — see top-of-file invariant 1.
            }
        }
    }

    private void MaybeRotate()
    {
        try
        {
            if (!File.Exists(_logPath))
            {
                return;
            }

            var info = new FileInfo(_logPath);
            if (info.Length < _rotationThresholdBytes)
            {
                return;
            }

            // Move the active log to .old (overwriting any prior .old —
            // single-generation retention). File.Move(overwrite: true) is
            // atomic on NTFS for files in the same volume.
            if (File.Exists(_rolloverPath))
            {
                File.Delete(_rolloverPath);
            }

            File.Move(_logPath, _rolloverPath);
        }
        catch
        {
            // If rotation fails (file in use by reader, ACL change, etc),
            // the next emit will try again. Worst case the file grows past
            // the threshold; not fatal.
        }
    }
}
