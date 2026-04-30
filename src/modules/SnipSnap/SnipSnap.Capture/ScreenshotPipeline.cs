// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-1.3 (FileSystemWatcher pipeline). Orchestrates
// keyboard hook → foreground snapshot → ring buffer → FSW Created → settle →
// redact → derive filename → embed XMP → atomic rename. Implements all five
// fail-closed modes from KTD-5 + spec.md SS-2.4.
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading;
using SnipSnap.Redaction;
using SnipSnap.Schema;

namespace SnipSnap.Capture;

/// <summary>
/// End-to-end orchestration: keyboard hook fires → foreground snapshot →
/// FileSystemWatcher matches a new PNG to the most recent context →
/// redaction pipeline → filename derivation → XMP embed → atomic rename.
/// <para>
/// Wraps <see cref="IKeyboardHookBridge"/> + <see cref="ForegroundSnapshotter"/>
/// + <see cref="RedactionPipeline"/> + <see cref="FilenameDeriver"/> +
/// <see cref="IPngWriter"/>. Test bindings: see
/// <see cref="TestKeyboardHookBridge"/> and any stub
/// <see cref="IPngWriter"/>.
/// </para>
/// </summary>
public sealed class ScreenshotPipeline : IDisposable
{
    private readonly IKeyboardHookBridge _hookBridge;
    private readonly ForegroundSnapshotter _snapshotter;
    private readonly RedactionPipeline _redactionPipeline;
    private readonly FilenameDeriver _filenameDeriver;
    private readonly IPngWriter _pngWriter;
    private readonly ScreenshotPipelineOptions _options;
    private readonly IRedactionLogger? _logger;
    private readonly IPipelineTelemetry? _telemetry;

    private readonly ConcurrentQueue<CaptureContext> _contextQueue = new();
    private FileSystemWatcher? _watcher;
    private bool _started;
    private bool _disposed;

    public ScreenshotPipeline(
        IKeyboardHookBridge hookBridge,
        ForegroundSnapshotter snapshotter,
        RedactionPipeline redactionPipeline,
        FilenameDeriver filenameDeriver,
        IPngWriter pngWriter,
        ScreenshotPipelineOptions options,
        IRedactionLogger? logger = null,
        IPipelineTelemetry? telemetry = null)
    {
        _hookBridge = hookBridge ?? throw new ArgumentNullException(nameof(hookBridge));
        _snapshotter = snapshotter ?? throw new ArgumentNullException(nameof(snapshotter));
        _redactionPipeline = redactionPipeline ?? throw new ArgumentNullException(nameof(redactionPipeline));
        _filenameDeriver = filenameDeriver ?? throw new ArgumentNullException(nameof(filenameDeriver));
        _pngWriter = pngWriter ?? throw new ArgumentNullException(nameof(pngWriter));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger;
        _telemetry = telemetry;
    }

    /// <summary>
    /// Subscribe to the keyboard hook and start the FileSystemWatcher. Idempotent.
    /// </summary>
    public void Start()
    {
        if (_started)
        {
            return;
        }

        _hookBridge.HotkeyFired += OnHotkeyFired;

        if (!Directory.Exists(_options.ScreenshotsFolder))
        {
            Directory.CreateDirectory(_options.ScreenshotsFolder);
        }

        _watcher = new FileSystemWatcher(_options.ScreenshotsFolder, "*.png")
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.CreationTime,
            EnableRaisingEvents = true,
            IncludeSubdirectories = false,
        };
        _watcher.Created += OnPngCreated;

        _started = true;
    }

    /// <summary>Unsubscribe and stop the watcher. Idempotent.</summary>
    public void Stop()
    {
        if (!_started)
        {
            return;
        }

        _hookBridge.HotkeyFired -= OnHotkeyFired;

        if (_watcher is not null)
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Created -= OnPngCreated;
            _watcher.Dispose();
            _watcher = null;
        }

        _started = false;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _disposed = true;
    }

    /// <summary>
    /// Internal entry point used by tests and by <see cref="OnPngCreated"/>.
    /// Processes a single newly-written PNG end-to-end. Public-internal so
    /// integration tests can drive it without spinning up FileSystemWatcher.
    /// </summary>
    internal void ProcessPngCreated(string pngPath, DateTimeOffset now)
    {
        try
        {
            ProcessPngCreatedCore(pngPath, now);
        }
        catch (Exception ex)
        {
            // KTD-5 outer guard. The file may end up un-renamed but it's never
            // lost — the pipeline never blocks the screenshot.
            _logger?.Warn($"Pipeline failure for {pngPath}: {ex.Message}", ex);
        }
    }

    /// <summary>Test surface — push a context into the queue without firing the bridge.</summary>
    internal void EnqueueContextForTest(CaptureContext context) => _contextQueue.Enqueue(context);

    /// <summary>Test surface — read the current queue depth.</summary>
    internal int ContextQueueDepth => _contextQueue.Count;

    private void OnHotkeyFired(object? sender, HotkeyFiredEventArgs e)
    {
        try
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var ctx = _snapshotter.Snapshot();
            sw.Stop();

            // Always emit snapshot latency — even on null (we still spent
            // time querying the foreground window).
            SafeEmitLatency("snapshot", sw.Elapsed.TotalMilliseconds);

            if (ctx is null)
            {
                _logger?.Warn("Snapshot returned null (no foreground window) — pipeline degrades to FSW-only mode for this capture.");
                SafeEmitFailure("A", string.Empty);
                return;
            }

            _contextQueue.Enqueue(ctx);
            EvictExpired(DateTimeOffset.UtcNow);
        }
        catch (Exception ex)
        {
            // KTD-5 — never let an exception escape the hook callback path.
            _logger?.Warn("OnHotkeyFired threw — swallowed.", ex);
            SafeEmitFailure("A", string.Empty);
        }
    }

    private void OnPngCreated(object sender, FileSystemEventArgs e)
    {
        // FileSystemWatcher's thread is the win32 worker — hand off to a
        // ThreadPool task so we don't block the OS event pump while we wait
        // for the settle delay.
        _ = ThreadPool.QueueUserWorkItem(_ => ProcessPngCreated(e.FullPath, DateTimeOffset.UtcNow));
    }

    private void ProcessPngCreatedCore(string pngPath, DateTimeOffset now)
    {
        // Step 1 — settle delay so Snipping Tool finishes flushing the PNG.
        Thread.Sleep(_options.WriteSettleDelay);

        // Step 2 — file may have been moved/deleted in the meantime.
        if (!File.Exists(pngPath))
        {
            _logger?.Warn($"PNG vanished before pipeline could process it: {pngPath}");
            return;
        }

        // Step 3 — context lookup. Evict TTL-expired entries first.
        EvictExpired(now);
        var context = TryDequeueMostRecent();

        if (context is null)
        {
            // Mode E (KTD-5): hotkey fires but no context found OR the file
            // was created without any preceding hotkey (manual paste, etc).
            // Fallback to timestamp-only filename. No metadata.
            SafeEmitFailure("E", string.Empty);
            FallbackTimestampOnlyRename(pngPath, now);
            return;
        }

        var totalSw = System.Diagnostics.Stopwatch.StartNew();

        // Step 4 — redact. RedactionPipeline never throws (KTD-5).
        var redactSw = System.Diagnostics.Stopwatch.StartNew();
        var redactionResult = _redactionPipeline.Redact(
            context.RawTitle,
            new SnipSnap.Redaction.AppContext(context.ProcessName, context.WindowClass));
        redactSw.Stop();
        SafeEmitLatency("redaction", redactSw.Elapsed.TotalMilliseconds);

        // Per-rule fire emit (one event per rule). Synthetic markers like
        // pipeline_failure / pipeline_partial flow through the same path
        // since they're useful signals for the redaction-policy refinement
        // story (Story 2.5).
        foreach (var rule in redactionResult.RulesFired)
        {
            SafeEmitRedactionRuleHit(rule, context.ProcessName);
        }

        // Step 5 — refine snip type from image dimensions when we can read
        // them. If image dims read fails (corrupt PNG, race), keep the
        // snapshot's Unknown and append pipeline_partial.
        var snipType = context.SnipType;
        var rulesFiredList = redactionResult.RulesFired.ToList();
        try
        {
            var (w, h) = ReadPngDimensions(pngPath);
            snipType = SnipTypeDetector.Detect(w, h, context.MonitorGeometry);
        }
        catch (Exception ex)
        {
            _logger?.Warn($"PNG dimension probe failed: {ex.Message}", ex);
            snipType = SnipType.Unknown;
        }

        if (snipType == SnipType.Unknown
            && !rulesFiredList.Contains(RedactionPipeline.PipelinePartialRule))
        {
            rulesFiredList.Add(RedactionPipeline.PipelinePartialRule);
        }

        // Step 6 — build metadata + serialize XMP / JSON.
        SnipSnapMetadata metadata;
        string xmp;
        string json;
        try
        {
            var xmpSw = System.Diagnostics.Stopwatch.StartNew();
            metadata = BuildMetadata(context, redactionResult, rulesFiredList, snipType);
            xmp = XmpSerializer.Serialize(metadata);
            json = XmpSerializer.SerializeJsonProjection(metadata);
            xmpSw.Stop();
            SafeEmitLatency("xmp", xmpSw.Elapsed.TotalMilliseconds);
        }
        catch (Exception ex)
        {
            // Mode B (KTD-5) — XMP / JSON serialization error. Rename the
            // file without metadata so the user still gets a friendly name.
            _logger?.Warn($"XMP serialize failed: {ex.Message}", ex);
            SafeEmitFailure("B", context.ProcessName);
            RenameWithoutMetadata(pngPath, context, redactionResult, now);
            return;
        }

        // Step 7 — embed iTXt chunks. PngWriterAdapter delegates to
        // SnipSnap.Schema.PngWriter (item 2). Failure → rename without metadata.
        try
        {
            _pngWriter.WriteItxtChunks(pngPath, xmp, json);
        }
        catch (Exception ex)
        {
            _logger?.Warn($"PngWriter.WriteItxtChunks failed: {ex.Message}", ex);
            SafeEmitFailure("D", context.ProcessName);
            RenameWithoutMetadata(pngPath, context, redactionResult, now);
            return;
        }

        // Step 8 — derive filename + atomic rename with collision suffix.
        try
        {
            var renameSw = System.Diagnostics.Stopwatch.StartNew();
            var newName = _filenameDeriver.Derive(context.ProcessName, redactionResult.Title, now);
            AtomicRenameWithCollisionSuffix(pngPath, newName);
            renameSw.Stop();
            SafeEmitLatency("rename", renameSw.Elapsed.TotalMilliseconds);
        }
        catch (Exception ex)
        {
            // Mode C (KTD-5) — filename sanitization / rename error. The
            // file already has metadata embedded; leaving it under the
            // original name is the least-destructive failure.
            _logger?.Warn($"Atomic rename failed: {ex.Message}", ex);
            SafeEmitFailure("C", context.ProcessName);
        }

        totalSw.Stop();

        // Final rollup — SnipCapturedEvent. Emitted last so the local-log
        // viewer can correlate the rollup with the per-stage events that
        // preceded it.
        try
        {
            _telemetry?.EmitSnipCaptured(
                snipType: snipType.ToString().ToLowerInvariant(),
                processName: context.ProcessName,
                bundleId: _redactionPipeline.BundleName,
                rulesFired: rulesFiredList,
                titleRedacted: redactionResult.WasRedacted,
                totalLatencyMs: totalSw.Elapsed.TotalMilliseconds);
        }
        catch
        {
            // Telemetry must never block the capture path.
        }
    }

    private void SafeEmitLatency(string stage, double ms)
    {
        try
        {
            _telemetry?.EmitLatency(stage, ms, _hookBridge is RealKeyboardHookBridge ? "real" : "degraded");
        }
        catch
        {
        }
    }

    private void SafeEmitFailure(string mode, string processName)
    {
        try
        {
            _telemetry?.EmitPipelineFailure(mode, processName);
        }
        catch
        {
        }
    }

    private void SafeEmitRedactionRuleHit(string ruleName, string processName)
    {
        try
        {
            _telemetry?.EmitRedactionRuleHit(ruleName, processName);
        }
        catch
        {
        }
    }

    private SnipSnapMetadata BuildMetadata(
        CaptureContext context,
        RedactionResult redactionResult,
        System.Collections.Generic.IReadOnlyList<string> rulesFired,
        SnipType snipType)
    {
        return new SnipSnapMetadata
        {
            SchemaVersion = SnipSnapMetadata.SchemaVersionConst,
            CapturedAt = context.CapturedAt,
            CaptureTool = _options.CaptureToolVersion,
            SnipType = snipType,
            App = new AppRecord
            {
                ProcessName = context.ProcessName,
                ProcessPath = context.ProcessPath,
                WindowClass = context.WindowClass,
            },
            Window = new WindowRecord
            {
                Title = redactionResult.Title,
                TitleRedacted = redactionResult.WasRedacted,
                RedactionRulesFired = rulesFired,
            },
            Source = null,
            Monitor = new MonitorRecord
            {
                Index = context.MonitorIndex,
                DpiScale = context.MonitorDpiScale,
                Geometry = context.MonitorGeometry,
            },
        };
    }

    private void FallbackTimestampOnlyRename(string pngPath, DateTimeOffset now)
    {
        try
        {
            var localTs = now.ToLocalTime().ToString("yyyy-MM-dd HHmmss", System.Globalization.CultureInfo.InvariantCulture);
            var newName = $"{localTs}.png";
            AtomicRenameWithCollisionSuffix(pngPath, newName);
        }
        catch (Exception ex)
        {
            _logger?.Warn($"Fallback timestamp-only rename failed: {ex.Message}", ex);
        }
    }

    private void RenameWithoutMetadata(string pngPath, CaptureContext context, RedactionResult redactionResult, DateTimeOffset now)
    {
        try
        {
            var newName = _filenameDeriver.Derive(context.ProcessName, redactionResult.Title, now);
            AtomicRenameWithCollisionSuffix(pngPath, newName);
        }
        catch (Exception ex)
        {
            _logger?.Warn($"Rename-without-metadata fallback failed: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Rename <paramref name="pngPath"/> to <paramref name="targetName"/> in
    /// the same directory. If a file with the target name exists, append
    /// <c>(2)</c>, <c>(3)</c>, ... per Story 1.2 acceptance.
    /// </summary>
    private static void AtomicRenameWithCollisionSuffix(string pngPath, string targetName)
    {
        var dir = Path.GetDirectoryName(pngPath) ?? string.Empty;
        var targetPath = Path.Combine(dir, targetName);

        if (string.Equals(Path.GetFullPath(targetPath), Path.GetFullPath(pngPath), StringComparison.OrdinalIgnoreCase))
        {
            // Already at the target name (rare — only happens when the
            // original FSW-named file matches our derived name byte-for-byte).
            return;
        }

        if (!File.Exists(targetPath))
        {
            File.Move(pngPath, targetPath, overwrite: false);
            return;
        }

        var stem = Path.GetFileNameWithoutExtension(targetName);
        var ext = Path.GetExtension(targetName);
        for (var n = 2; n < 1000; n++)
        {
            var candidate = Path.Combine(dir, $"{stem} ({n}){ext}");
            if (!File.Exists(candidate))
            {
                File.Move(pngPath, candidate, overwrite: false);
                return;
            }
        }

        throw new IOException($"Exhausted collision suffixes for {targetName}");
    }

    private CaptureContext? TryDequeueMostRecent()
    {
        // Drain to a list, take the most recent, requeue nothing — we only
        // ever consume the freshest context per spec.md SS-1.3 step 2.
        // Older contexts are discarded so we don't reuse stale snapshots.
        CaptureContext? mostRecent = null;
        while (_contextQueue.TryDequeue(out var ctx))
        {
            if (mostRecent is null || ctx.CapturedAt > mostRecent.CapturedAt)
            {
                mostRecent = ctx;
            }
        }

        return mostRecent;
    }

    private void EvictExpired(DateTimeOffset now)
    {
        // ConcurrentQueue doesn't expose peek-and-mutate, so we drain into a
        // staging list, filter, and requeue. TTL eviction runs on every
        // hotkey-fire and on every PNG-create so the queue stays bounded.
        var staging = new System.Collections.Generic.List<CaptureContext>();
        while (_contextQueue.TryDequeue(out var ctx))
        {
            if (now - ctx.CapturedAt <= _options.ContextTtl)
            {
                staging.Add(ctx);
            }
        }

        foreach (var ctx in staging)
        {
            _contextQueue.Enqueue(ctx);
        }
    }

    private static (int Width, int Height) ReadPngDimensions(string pngPath)
    {
        // Minimal PNG header probe. Avoids dragging System.Drawing into the
        // hot path; the IHDR chunk lives at fixed offset 16 (8-byte signature
        // + 4-byte length + 4-byte type "IHDR" = byte 16). Width and height
        // are the next 8 bytes, big-endian.
        using var fs = File.OpenRead(pngPath);
        Span<byte> header = stackalloc byte[24];
        var read = fs.Read(header);
        if (read < 24)
        {
            throw new InvalidDataException("PNG too short to read IHDR.");
        }

        int width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
        int height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
        return (width, height);
    }
}
