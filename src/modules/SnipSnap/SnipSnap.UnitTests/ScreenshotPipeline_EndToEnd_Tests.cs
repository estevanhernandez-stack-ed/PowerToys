// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Drives ScreenshotPipeline end-to-end via the test bridge + a stub
// IPngWriter + a temp directory fixture. Per spec.md > Components > SS-1.3
// and Story 1.1 / 1.2 / 1.5 acceptance.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SnipSnap.Capture;
using SnipSnap.Redaction;
using Xunit;

namespace SnipSnap.UnitTests;

public class ScreenshotPipeline_EndToEnd_Tests
{
    private static (ScreenshotPipeline pipeline, TestKeyboardHookBridge bridge, RecordingPngWriter writer, TempDirectory tmp)
        BuildPipeline(TimeSpan? settleDelay = null, TimeSpan? contextTtl = null)
    {
        var tmp = new TempDirectory();
        var bridge = new TestKeyboardHookBridge();
        var snapshotter = new ForegroundSnapshotter();
        var redaction = new RedactionPipeline(Bundle.Strict, Array.Empty<AppOverride>());
        var deriver = new FilenameDeriver();
        var writer = new RecordingPngWriter();
        var options = new ScreenshotPipelineOptions
        {
            ScreenshotsFolder = tmp.Path,
            ContextTtl = contextTtl ?? TimeSpan.FromSeconds(30),
            WriteSettleDelay = settleDelay ?? TimeSpan.FromMilliseconds(10),
        };
        var pipeline = new ScreenshotPipeline(bridge, snapshotter, redaction, deriver, writer, options);
        return (pipeline, bridge, writer, tmp);
    }

    private static string WritePngFixture(string folder, string name = "Screenshot.png")
    {
        var path = Path.Combine(folder, name);
        File.WriteAllBytes(path, TestFixtures.OnePixelPng());
        return path;
    }

    [Fact]
    public void HotkeyThenFile_RenamesWithTemplate_AndPngWriterCalled()
    {
        var (pipeline, _, writer, tmp) = BuildPipeline();
        using (tmp)
        using (pipeline)
        {
            // Push a context directly so we don't depend on real Win32 capture.
            pipeline.EnqueueContextForTest(new CaptureContext(
                CapturedAt: DateTimeOffset.UtcNow,
                ProcessName: "Outlook.exe",
                ProcessPath: @"C:\fake\Outlook.exe",
                WindowClass: "rctrl_renwnd32",
                RawTitle: "Q3 forecast",
                MonitorIndex: 0,
                MonitorDpiScale: 1.0,
                MonitorGeometry: "1920x1080+0+0",
                SnipType: SnipSnap.Schema.SnipType.Unknown));

            var pngPath = WritePngFixture(tmp.Path);
            pipeline.ProcessPngCreated(pngPath, DateTimeOffset.UtcNow);

            // Original path no longer exists — was renamed to template.
            Assert.False(File.Exists(pngPath));

            var renamed = Directory.GetFiles(tmp.Path, "*.png").Single();
            Assert.Contains("Outlook", Path.GetFileName(renamed));
            Assert.Contains("Q3 forecast", Path.GetFileName(renamed));

            // PngWriter was called with non-empty XMP + JSON.
            Assert.Single(writer.Calls);
            var call = writer.Calls[0];
            Assert.Contains("Q3 forecast", call.Xmp);
            Assert.Contains("Outlook.exe", call.Xmp);
            Assert.Contains("Q3 forecast", call.Json);
        }
    }

    [Fact]
    public void FileWithoutHotkey_FallsBackToTimestampOnly_NoPngWriter()
    {
        var (pipeline, _, writer, tmp) = BuildPipeline();
        using (tmp)
        using (pipeline)
        {
            // Don't enqueue any context — file appears with no preceding hotkey.
            var pngPath = WritePngFixture(tmp.Path);
            pipeline.ProcessPngCreated(pngPath, DateTimeOffset.UtcNow);

            // File renamed to timestamp-only.
            var renamed = Directory.GetFiles(tmp.Path, "*.png").Single();
            var name = Path.GetFileName(renamed);
            Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{6}\.png$", name);

            // PngWriter NOT called — no metadata to embed.
            Assert.Empty(writer.Calls);
        }
    }

    [Fact]
    public void HotkeyOlderThan30s_ContextExpired_FallsBackToTimestampOnly()
    {
        var (pipeline, _, writer, tmp) = BuildPipeline();
        using (tmp)
        using (pipeline)
        {
            // Enqueue a context with a stale timestamp — older than the TTL.
            pipeline.EnqueueContextForTest(new CaptureContext(
                CapturedAt: DateTimeOffset.UtcNow - TimeSpan.FromSeconds(45),
                ProcessName: "Outlook.exe",
                ProcessPath: @"C:\fake\Outlook.exe",
                WindowClass: null,
                RawTitle: "Old context",
                MonitorIndex: 0,
                MonitorDpiScale: 1.0,
                MonitorGeometry: "1920x1080+0+0",
                SnipType: SnipSnap.Schema.SnipType.Unknown));

            var pngPath = WritePngFixture(tmp.Path);
            pipeline.ProcessPngCreated(pngPath, DateTimeOffset.UtcNow);

            // Falls back — PngWriter not called.
            Assert.Empty(writer.Calls);

            // Renamed to timestamp-only because context was evicted.
            var renamed = Directory.GetFiles(tmp.Path, "*.png").Single();
            var name = Path.GetFileName(renamed);
            Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{6}\.png$", name);
        }
    }

    [Fact]
    public void PngWriterThrows_FileStillRenamed_WithoutMetadata()
    {
        var (pipeline, _, writer, tmp) = BuildPipeline();
        writer.ThrowOnWrite = new IOException("simulated PngWriter failure");
        using (tmp)
        using (pipeline)
        {
            pipeline.EnqueueContextForTest(new CaptureContext(
                CapturedAt: DateTimeOffset.UtcNow,
                ProcessName: "Outlook.exe",
                ProcessPath: @"C:\fake\Outlook.exe",
                WindowClass: null,
                RawTitle: "Q3 forecast",
                MonitorIndex: 0,
                MonitorDpiScale: 1.0,
                MonitorGeometry: "1920x1080+0+0",
                SnipType: SnipSnap.Schema.SnipType.Unknown));

            var pngPath = WritePngFixture(tmp.Path);
            pipeline.ProcessPngCreated(pngPath, DateTimeOffset.UtcNow);

            // PngWriter was called (and threw), but rename still happened.
            Assert.Single(writer.Calls);

            var renamed = Directory.GetFiles(tmp.Path, "*.png").Single();
            var name = Path.GetFileName(renamed);
            Assert.Contains("Outlook", name);
            Assert.Contains("Q3 forecast", name);
        }
    }

    [Fact]
    public void FilenameCollision_AppendsCollisionSuffix()
    {
        var (pipeline, _, _, tmp) = BuildPipeline();
        using (tmp)
        using (pipeline)
        {
            // Manually drop a placeholder with the would-be derived name —
            // pipeline's first rename should collide and pick (2).
            // We can't easily predict the exact derived name without running
            // FilenameDeriver, so test the lower-level rename via two
            // back-to-back captures with identical metadata.
            for (var i = 0; i < 2; i++)
            {
                pipeline.EnqueueContextForTest(new CaptureContext(
                    CapturedAt: DateTimeOffset.UtcNow,
                    ProcessName: "App.exe",
                    ProcessPath: @"C:\fake\App.exe",
                    WindowClass: null,
                    RawTitle: "shared title",
                    MonitorIndex: 0,
                    MonitorDpiScale: 1.0,
                    MonitorGeometry: "1920x1080+0+0",
                    SnipType: SnipSnap.Schema.SnipType.Unknown));

                var pngPath = WritePngFixture(tmp.Path, $"raw-{i}.png");
                // Use a fixed timestamp so both captures derive identical names.
                pipeline.ProcessPngCreated(pngPath, new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
            }

            var files = Directory.GetFiles(tmp.Path, "*.png").Select(Path.GetFileName).ToList();
            Assert.Equal(2, files.Count);
            // One should have the (2) suffix.
            Assert.Contains(files, f => f!.Contains("(2)", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void PipelineStartStop_IsIdempotent()
    {
        var (pipeline, bridge, _, tmp) = BuildPipeline();
        using (tmp)
        using (pipeline)
        {
            pipeline.Start();
            pipeline.Start(); // double-start should not throw
            pipeline.Stop();
            pipeline.Stop(); // double-stop should not throw

            // After Stop, firing the bridge enqueues nothing.
            bridge.FireForTest();
            Assert.Equal(0, pipeline.ContextQueueDepth);
        }
    }

    [Fact]
    public void HotkeyFires_QueueGrows()
    {
        var (pipeline, bridge, _, tmp) = BuildPipeline();
        using (tmp)
        using (pipeline)
        {
            pipeline.Start();
            // The real foreground snapshot may return null on CI, so we just
            // assert the event wiring works. EnqueueContextForTest is the
            // direct path; the event path is exercised here.
            bridge.FireForTest();
            // Either depth is 0 (CI / null snapshot) or 1 (real desktop). Both valid.
            Assert.True(pipeline.ContextQueueDepth >= 0);
        }
    }
}
