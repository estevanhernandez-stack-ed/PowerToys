// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Composition root for the SnipSnap.UI app. Wires all four libraries
// (Schema / Redaction / Capture / Schema) into a single live pipeline that
// the WPF shell hosts. Per item 5's predecessor contract, RealKeyboardHookBridge
// construction MUST be wrapped in try/catch — the C++ DLL (item 5) may fail
// to activate (UAC, secure desktop, missing DLL) and the pipeline must
// degrade gracefully to FileSystemWatcher-only mode without crashing the UI.
using System;
using System.Collections.Generic;
using System.IO;
using SnipSnap.Capture;
using SnipSnap.Redaction;
using SnipSnap.UI.Settings;
using SnipSnap.UI.Telemetry;

namespace SnipSnap.UI;

/// <summary>
/// Composition root for the SnipSnap UI. Owns the keyboard-hook bridge,
/// foreground snapshotter, redaction pipeline, filename deriver, PNG writer,
/// and screenshot pipeline. <see cref="Start"/> wires the full chain;
/// <see cref="Dispose"/> tears it down.
/// </summary>
public sealed class SnipSnapHost : IDisposable
{
    private readonly IUserSettings _settings;
    private readonly ITelemetryEmitter _telemetry;
    private readonly PreviewRingBuffer _previewRing;
    private readonly IKeyboardHookBridge _bridge;
    private readonly bool _ownsBridge;
    private readonly ForegroundSnapshotter _snapshotter;
    private readonly RedactionPipeline _redactionPipeline;
    private readonly FilenameDeriver _filenameDeriver;
    private readonly IPngWriter _pngWriter;
    private readonly ScreenshotPipeline _pipeline;
    private bool _started;
    private bool _disposed;
    private bool _capturePaused;

    /// <summary>
    /// Build the host. Wraps <see cref="RealKeyboardHookBridge"/> construction
    /// in try/catch per item 5's contract — when the C++ DLL fails to activate,
    /// the bridge falls back to <see cref="TestKeyboardHookBridge"/> + emits a
    /// degraded-mode telemetry event so the settings page can surface the
    /// status to the user.
    /// </summary>
    public SnipSnapHost(IUserSettings settings, ITelemetryEmitter? telemetry = null)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _telemetry = telemetry ?? new StubTelemetryEmitter();
        _previewRing = new PreviewRingBuffer();

        // Step 1 — keyboard-hook bridge. Per item 5's predecessor contract,
        // RealKeyboardHookBridge construction may throw KeyboardHookUnavailableException
        // (DLL missing, non-Windows, activation factory failure). Catch and
        // fall back so the UI can still launch.
        try
        {
            var realBridge = new RealKeyboardHookBridge
            {
                InterceptWinShiftS = settings.InterceptWinShiftS.Value,
            };
            _bridge = realBridge;
            _ownsBridge = true;
            IsKeyboardHookActive = true;
        }
        catch (KeyboardHookUnavailableException ex)
        {
            _telemetry.EmitDegradedMode($"Keyboard hook unavailable: {ex.Message}");
            _bridge = new TestKeyboardHookBridge
            {
                InterceptWinShiftS = settings.InterceptWinShiftS.Value,
            };
            _ownsBridge = true;
            IsKeyboardHookActive = false;
        }

        // Wire live setting → bridge property so the checkbox in the UI
        // toggles the hook in-place (no restart).
        settings.InterceptWinShiftS.PropertyChanged += (_, _) =>
        {
            try
            {
                _bridge.InterceptWinShiftS = settings.InterceptWinShiftS.Value;
            }
            catch
            {
                // Swallowed — degraded-mode bridges may reject set; not fatal.
            }
        };

        _snapshotter = new ForegroundSnapshotter();

        var bundle = ResolveBundle(settings.RedactionBundle.Value, settings.CustomRules);
        _redactionPipeline = new RedactionPipeline(
            bundle,
            new List<AppOverride>(settings.PerAppOverrides));

        _filenameDeriver = new FilenameDeriver(settings.FilenameTemplate.Value);
        _pngWriter = new PngWriterAdapter();

        var screenshotsFolder = ResolveScreenshotsFolder();
        var options = new ScreenshotPipelineOptions
        {
            ScreenshotsFolder = screenshotsFolder,
            FilenameTemplate = settings.FilenameTemplate.Value,
        };

        // Wire the canonical event surface into the pipeline via an adapter.
        // The pipeline sees a thin IPipelineTelemetry interface and never
        // takes a dependency on the UI csproj's record types or the JSONL
        // writer.
        var pipelineTelemetry = new PipelineTelemetryAdapter(_telemetry);

        _pipeline = new ScreenshotPipeline(
            _bridge,
            _snapshotter,
            _redactionPipeline,
            _filenameDeriver,
            _pngWriter,
            options,
            logger: null,
            telemetry: pipelineTelemetry);
    }

    /// <summary>
    /// True iff the underlying keyboard-hook bridge is the real Win32 hook
    /// AND <see cref="IKeyboardHookBridge.Register"/> reported success
    /// (<c>IsRegistered = true</c>). False = degraded mode (FileSystemWatcher
    /// only — no per-hotkey context capture). Surfaced by the settings page
    /// status row.
    /// </summary>
    public bool IsKeyboardHookActive { get; private set; }

    /// <summary>The shared preview ring buffer; the Preview page's ViewModel
    /// snapshots this for display. Originals live in volatile memory only —
    /// PRD invariant 5 (no on-disk vault).</summary>
    public PreviewRingBuffer PreviewRing => _previewRing;

    /// <summary>The composed redaction pipeline. Exposed for the Preview
    /// page's "test redaction now" surface.</summary>
    public RedactionPipeline RedactionPipeline => _redactionPipeline;

    /// <summary>
    /// Pause toggle for the standalone tray's "Pause SnipSnap" menu item.
    /// When paused, the keyboard hook stays installed but
    /// <see cref="InterceptWinShiftS"/> is forced false so chord matching
    /// no-ops on the C++ side. Restoring resumes the previous setting.
    /// Additive surface for SnipSnap.Standalone (item 8); the PowerToys-
    /// host path doesn't consume this — its "pause" semantic comes from
    /// the runner's enable/disable lifecycle.
    /// </summary>
    public bool IsCapturePaused
    {
        get => _capturePaused;
        set
        {
            if (_capturePaused == value)
            {
                return;
            }

            _capturePaused = value;
            try
            {
                // When paused, force-stop chord interception. On resume,
                // restore the user's setting.
                _bridge.InterceptWinShiftS = !value && _settings.InterceptWinShiftS.Value;
            }
            catch
            {
                // Degraded-mode bridge may reject; not fatal.
            }

            // Emit a UserFeedbackEvent so the local log records pause/resume.
            try
            {
                _telemetry.EmitUserFeedback(new UserFeedbackEvent(
                    DateTimeOffset.UtcNow,
                    value ? nameof(UserFeedbackKind.CapturePaused) : nameof(UserFeedbackKind.CaptureResumed)));
            }
            catch
            {
                // Telemetry must never block.
            }
        }
    }

    /// <summary>
    /// Trigger an immediate snapshot via the configured bridge — used by the
    /// standalone tray's "Take Test Snip" menu item. When the bridge is a
    /// <see cref="TestKeyboardHookBridge"/>, this calls FireForTest. When the
    /// bridge is the real Win32 hook, this method is a no-op (the user's
    /// expectation is to press the real Win+Shift+S chord; injecting a
    /// synthetic SendInput keystroke is gated to v0.2 to keep accidental-
    /// fire risk contained). Additive surface for item 8.
    /// </summary>
    public void TriggerTestCapture()
    {
        if (_disposed || !_started)
        {
            return;
        }

        if (_bridge is TestKeyboardHookBridge testBridge)
        {
            // Fire a synthetic SnipCapturedEvent with appBucket=tray-test so
            // the local log distinguishes synthetic test snips from real
            // Win+Shift+S captures (predecessor item 8's flagged context).
            try
            {
                _telemetry.EmitSnipCaptured(new SnipCapturedEvent(
                    Timestamp: DateTimeOffset.UtcNow,
                    SnipType: "tray-test",
                    AppBucket: "tray-test",
                    BundleId: _redactionPipeline.BundleName,
                    RulesFired: System.Array.Empty<string>(),
                    TitleRedacted: false,
                    LatencyMs: 0));
            }
            catch
            {
                // Telemetry must never block.
            }

            testBridge.FireForTest();
        }
    }

    /// <summary>
    /// Start the pipeline. Subscribes to the keyboard hook and starts the
    /// FileSystemWatcher. Idempotent.
    /// </summary>
    public void Start()
    {
        if (_started || _disposed)
        {
            return;
        }

        _pipeline.Start();

        if (_bridge is RealKeyboardHookBridge realBridge)
        {
            try
            {
                realBridge.Register();
                IsKeyboardHookActive = realBridge.IsRegistered;
                if (!IsKeyboardHookActive)
                {
                    _telemetry.EmitDegradedMode("Keyboard hook registered=false (UAC / secure desktop denied).");
                }
            }
            catch (Exception ex)
            {
                _telemetry.EmitDegradedMode($"Keyboard hook Register threw: {ex.Message}");
                IsKeyboardHookActive = false;
            }
        }

        _started = true;
    }

    /// <summary>Stop the pipeline. Idempotent.</summary>
    public void Stop()
    {
        if (!_started)
        {
            return;
        }

        try
        {
            if (_bridge is RealKeyboardHookBridge realBridge)
            {
                realBridge.Unregister();
            }
        }
        catch
        {
            // Unregister errors are non-fatal at shutdown.
        }

        _pipeline.Stop();
        _started = false;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _pipeline.Dispose();
        if (_ownsBridge && _bridge is IDisposable d)
        {
            d.Dispose();
        }

        _previewRing.Dispose();
        _disposed = true;
    }

    private static Bundle ResolveBundle(BundleId id, IList<UserRule> customRules)
    {
        return id switch
        {
            BundleId.Strict => Bundle.Strict,
            BundleId.Balanced => Bundle.Balanced,
            BundleId.Permissive => Bundle.Permissive,
            BundleId.Custom => Bundle.Custom(
                Bundle.Strict.ActiveRuleNames,
                new List<UserRule>(customRules)),
            _ => Bundle.Strict,
        };
    }

    private string ResolveScreenshotsFolder()
    {
        // Default path per Story 1.2 acceptance #7 — %USERPROFILE%\Pictures\Screenshots.
        // Item 6's settings UI exposes the override; that surface lives in
        // the page-level VMs. For v0.1, we use the fixed default — Story 1.2's
        // configurable path is gated behind a v0.2 settings field.
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var picturesScreenshots = Path.Combine(userProfile, "Pictures", "Screenshots");
        return picturesScreenshots;
    }
}
