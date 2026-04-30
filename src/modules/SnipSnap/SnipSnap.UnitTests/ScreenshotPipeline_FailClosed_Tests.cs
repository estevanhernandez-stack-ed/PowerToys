// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-2.4 + KTD-5: five named failure modes degrade
// to a successful-but-context-less capture. The screenshot is never blocked.
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using SnipSnap.Capture;
using SnipSnap.Redaction;
using Xunit;

namespace SnipSnap.UnitTests;

public class ScreenshotPipeline_FailClosed_Tests
{
    private static (ScreenshotPipeline pipeline, RecordingPngWriter writer, TempDirectory tmp, RedactionPipeline redaction)
        BuildPipeline(Bundle? bundle = null)
    {
        var tmp = new TempDirectory();
        var bridge = new TestKeyboardHookBridge();
        var snapshotter = new ForegroundSnapshotter();
        var redaction = new RedactionPipeline(bundle ?? Bundle.Strict, Array.Empty<AppOverride>());
        var deriver = new FilenameDeriver();
        var writer = new RecordingPngWriter();
        var options = new ScreenshotPipelineOptions
        {
            ScreenshotsFolder = tmp.Path,
            ContextTtl = TimeSpan.FromSeconds(30),
            WriteSettleDelay = TimeSpan.FromMilliseconds(10),
        };
        var pipeline = new ScreenshotPipeline(bridge, snapshotter, redaction, deriver, writer, options);
        return (pipeline, writer, tmp, redaction);
    }

    private static string WritePngFixture(string folder, string name = "Screenshot.png")
    {
        var path = Path.Combine(folder, name);
        File.WriteAllBytes(path, TestFixtures.OnePixelPng());
        return path;
    }

    [Fact]
    public void ModeA_RegexErrorInRedaction_PipelineFailureRuleAppendsToMetadata()
    {
        // Catastrophic-backtracking custom rule with 1ms timeout — the .NET
        // regex engine throws RegexMatchTimeoutException, RedactionPipeline
        // catches it and appends pipeline_failure to RulesFired. We assert
        // the XMP that lands in PngWriter contains the sentinel.
        var poison = new UserRule(
            "POISON",
            new Regex(@"^(a+)+$", RegexOptions.None, TimeSpan.FromMilliseconds(1)),
            "[NEVER]",
            ReplaceWholeTitle: false);
        var custom = Bundle.Custom(new[] { LayerA.EmailAddress }, new[] { poison });

        var (pipeline, writer, tmp, _) = BuildPipeline(custom);
        using (tmp)
        using (pipeline)
        {
            // Long 'a's + '!' — forces catastrophic backtrack until timeout fires.
            var poisonInput = new string('a', 30) + "!";
            pipeline.EnqueueContextForTest(new CaptureContext(
                CapturedAt: DateTimeOffset.UtcNow,
                ProcessName: "Code.exe",
                ProcessPath: @"C:\fake\Code.exe",
                WindowClass: null,
                RawTitle: poisonInput,
                MonitorIndex: 0,
                MonitorDpiScale: 1.0,
                MonitorGeometry: "1920x1080+0+0",
                SnipType: SnipSnap.Schema.SnipType.Unknown));

            var pngPath = WritePngFixture(tmp.Path);
            pipeline.ProcessPngCreated(pngPath, DateTimeOffset.UtcNow);

            // PngWriter saw the metadata; XMP includes pipeline_failure.
            Assert.Single(writer.Calls);
            Assert.Contains(RedactionPipeline.PipelineFailureRule, writer.Calls[0].Xmp);
        }
    }

    [Fact]
    public void ModeB_XmpSerializationError_FileStillRenamed()
    {
        var (pipeline, writer, tmp, _) = BuildPipeline();
        writer.ThrowOnWrite = new InvalidDataException("simulated XMP write failure");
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

            // File was renamed without metadata — friendly name still exists.
            Assert.False(File.Exists(pngPath));
            var renamed = Directory.GetFiles(tmp.Path, "*.png").Single();
            Assert.Contains("Outlook", Path.GetFileName(renamed));
        }
    }

    [Fact]
    public void ModeC_ProcessNameWithBadBytes_FallsBackGracefully()
    {
        var (pipeline, writer, tmp, _) = BuildPipeline();
        using (tmp)
        using (pipeline)
        {
            // Process name composed entirely of illegal-filename characters.
            // FilenameDeriver folds it to "snipsnap" so the rename never fails.
            pipeline.EnqueueContextForTest(new CaptureContext(
                CapturedAt: DateTimeOffset.UtcNow,
                ProcessName: "<<>>:::|||???",
                ProcessPath: @"C:\fake\bad.exe",
                WindowClass: null,
                RawTitle: "title",
                MonitorIndex: 0,
                MonitorDpiScale: 1.0,
                MonitorGeometry: "1920x1080+0+0",
                SnipType: SnipSnap.Schema.SnipType.Unknown));

            var pngPath = WritePngFixture(tmp.Path);
            pipeline.ProcessPngCreated(pngPath, DateTimeOffset.UtcNow);

            // Rename succeeded — file no longer at original path.
            Assert.False(File.Exists(pngPath));
            // PngWriter was still called even with a sketchy process name.
            Assert.Single(writer.Calls);
        }
    }

    [Fact]
    public void ModeD_TitleCaptureError_SnapshotterReturnsNull_PipelineDegrades()
    {
        // Direct-test analog: ForegroundSnapshotter.Snapshot returns null on
        // GetWindowText / Win32Exception failures (asserted directly in
        // ForegroundSnapshotter_Tests). Here we assert the pipeline degrades
        // when no context is enqueued — the orchestrated equivalent.
        var (pipeline, writer, tmp, _) = BuildPipeline();
        using (tmp)
        using (pipeline)
        {
            // Don't enqueue ANY context — simulates "snapshotter returned null".
            var pngPath = WritePngFixture(tmp.Path);
            pipeline.ProcessPngCreated(pngPath, DateTimeOffset.UtcNow);

            // No PngWriter call (no metadata to embed).
            Assert.Empty(writer.Calls);
            // File renamed to timestamp-only fallback.
            var renamed = Directory.GetFiles(tmp.Path, "*.png").Single();
            Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{6}\.png$", Path.GetFileName(renamed));
        }
    }

    [Fact]
    public void ModeE_HotkeyFiresButNoFile_ContextEvictedAfterTtl()
    {
        var (pipeline, writer, tmp, _) = BuildPipeline();
        using (tmp)
        using (pipeline)
        {
            // Push a 45-second-old context — past the 30s TTL.
            pipeline.EnqueueContextForTest(new CaptureContext(
                CapturedAt: DateTimeOffset.UtcNow - TimeSpan.FromSeconds(45),
                ProcessName: "Outlook.exe",
                ProcessPath: @"C:\fake\Outlook.exe",
                WindowClass: null,
                RawTitle: "stale title",
                MonitorIndex: 0,
                MonitorDpiScale: 1.0,
                MonitorGeometry: "1920x1080+0+0",
                SnipType: SnipSnap.Schema.SnipType.Unknown));

            // Now process a PNG — the stale context should evict before lookup.
            var pngPath = WritePngFixture(tmp.Path);
            pipeline.ProcessPngCreated(pngPath, DateTimeOffset.UtcNow);

            // No metadata embed — context was evicted.
            Assert.Empty(writer.Calls);
            // No orphan in queue afterwards.
            Assert.Equal(0, pipeline.ContextQueueDepth);
        }
    }
}
