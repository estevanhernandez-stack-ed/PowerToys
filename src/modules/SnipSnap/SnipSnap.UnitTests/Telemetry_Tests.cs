// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Item 9 — Telemetry surface tests.
//   - JsonLineTelemetryEmitter writes one JSONL line per event
//   - Rotation triggers at threshold + .old file holds prior content
//   - Disable toggle gates emits per-call
//   - Emit path never throws (corrupt path, etc)
//   - AppBucketAllowlist allows known + buckets unknowns as "other"
//   - Reflection scan: PRD invariant 2 — no "title" / "url" / "imageData"
//     property names (other than the allowlisted TitleRedacted boolean)
//   - Local grep equivalent of the CI invariant-2 check
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using SnipSnap.UI.Telemetry;
using Xunit;

namespace SnipSnap.UnitTests;

public class Telemetry_Tests
{
    private static string TempLogPath() => Path.Combine(Path.GetTempPath(), $"snipsnap-tel-{Guid.NewGuid():N}.log");

    [Fact]
    public void JsonLineTelemetryEmitter_AppendsLineDelimitedJson()
    {
        var path = TempLogPath();
        try
        {
            using var emitter = new JsonLineTelemetryEmitter(path, () => true);

            emitter.EmitSnipCaptured(new SnipCapturedEvent(
                DateTimeOffset.UtcNow,
                "window",
                "outlook.exe",
                "Strict",
                new[] { "EMAIL_ADDRESS" },
                true,
                42.0));
            emitter.EmitRedactionRuleHit(new RedactionRuleHitEvent(
                DateTimeOffset.UtcNow, "EMAIL_ADDRESS", "outlook.exe"));
            emitter.EmitPipelineFailure(new PipelineFailureEvent(
                DateTimeOffset.UtcNow, "B", "chrome.exe"));
            emitter.EmitLatency(new LatencyEvent(
                DateTimeOffset.UtcNow, "snapshot", 1.7, "real"));
            emitter.EmitUserFeedback(new UserFeedbackEvent(
                DateTimeOffset.UtcNow, "OverRedacted"));

            var lines = File.ReadAllLines(path);
            Assert.Equal(5, lines.Length);

            // Each line must be a valid JSON object with an "event" discriminator.
            foreach (var line in lines)
            {
                using var doc = JsonDocument.Parse(line);
                Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);
                Assert.True(doc.RootElement.TryGetProperty("event", out _));
            }

            // Spot-check shape: the SnipCaptured line carries snipType + bundleId.
            using (var doc = JsonDocument.Parse(lines[0]))
            {
                Assert.Equal("SnipCaptured", doc.RootElement.GetProperty("event").GetString());
                Assert.Equal("window", doc.RootElement.GetProperty("snipType").GetString());
                Assert.Equal("Strict", doc.RootElement.GetProperty("bundleId").GetString());
            }
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void JsonLineTelemetryEmitter_RotatesAtThreshold()
    {
        var path = TempLogPath();
        var oldPath = path + ".old";
        try
        {
            // 1KB threshold so the test rolls over after a handful of emits.
            using var emitter = new JsonLineTelemetryEmitter(path, () => true, rotationThresholdBytes: 1024);

            // Emit until the active log has rolled at least once.
            for (int i = 0; i < 200; i++)
            {
                emitter.EmitLatency(new LatencyEvent(
                    DateTimeOffset.UtcNow, "snapshot", i, "real"));
            }

            Assert.True(File.Exists(oldPath), $".old file should exist after rotation: {oldPath}");
            // Active log exists post-rotation (next emit re-creates it).
            Assert.True(File.Exists(path), "Active log should exist after rotation");

            // .old should hold real content.
            var oldContent = File.ReadAllText(oldPath);
            Assert.NotEmpty(oldContent);
            Assert.Contains("Latency", oldContent);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(oldPath)) File.Delete(oldPath);
        }
    }

    [Fact]
    public void JsonLineTelemetryEmitter_RespectsDisableToggle()
    {
        var path = TempLogPath();
        try
        {
            var enabled = false;
            using var emitter = new JsonLineTelemetryEmitter(path, () => enabled);

            // Emits while disabled produce nothing.
            emitter.EmitLatency(new LatencyEvent(DateTimeOffset.UtcNow, "snapshot", 1.0, "real"));
            emitter.EmitDegradedMode("test");
            Assert.False(File.Exists(path));

            // Flip the toggle — emits land.
            enabled = true;
            emitter.EmitLatency(new LatencyEvent(DateTimeOffset.UtcNow, "redaction", 2.0, "real"));
            Assert.True(File.Exists(path));
            Assert.Single(File.ReadAllLines(path));

            // Flip back — no further emits.
            enabled = false;
            emitter.EmitLatency(new LatencyEvent(DateTimeOffset.UtcNow, "xmp", 3.0, "real"));
            Assert.Single(File.ReadAllLines(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void JsonLineTelemetryEmitter_NeverThrows_OnCorruptPath()
    {
        // An impossible path — colon characters at non-drive-letter position
        // are reserved on Windows and fail with InvalidArgument.
        var badPath = Path.Combine(Path.GetTempPath(), "snipsnap-tel-bad", "name:with:colons", "telemetry.log");

        // Construction itself must not throw — the directory creation is
        // wrapped in try/catch.
        using var emitter = new JsonLineTelemetryEmitter(badPath, () => true);

        // Every emit path must be silent.
        var ex = Record.Exception(() =>
        {
            emitter.EmitLatency(new LatencyEvent(DateTimeOffset.UtcNow, "snapshot", 1.0, "real"));
            emitter.EmitSnipCaptured(new SnipCapturedEvent(
                DateTimeOffset.UtcNow, "window", "other", "Strict",
                Array.Empty<string>(), false, 0));
            emitter.EmitRedactionRuleHit(new RedactionRuleHitEvent(
                DateTimeOffset.UtcNow, "RULE", "other"));
            emitter.EmitPipelineFailure(new PipelineFailureEvent(
                DateTimeOffset.UtcNow, "A", "other"));
            emitter.EmitUserFeedback(new UserFeedbackEvent(
                DateTimeOffset.UtcNow, "OverRedacted"));
            emitter.EmitDegradedMode("test reason");
        });

        Assert.Null(ex);
    }

    [Fact]
    public void JsonLineTelemetryEmitter_NeverThrows_OnNullEvent()
    {
        var path = TempLogPath();
        try
        {
            using var emitter = new JsonLineTelemetryEmitter(path, () => true);

            // Null events should drop silently — never throw NullReferenceException.
            var ex = Record.Exception(() =>
            {
                emitter.EmitSnipCaptured(null!);
                emitter.EmitRedactionRuleHit(null!);
                emitter.EmitPipelineFailure(null!);
                emitter.EmitLatency(null!);
                emitter.EmitUserFeedback(null!);
            });
            Assert.Null(ex);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void AppBucketAllowlist_AllowsKnownAppsAndBucketsOther()
    {
        // Allowlisted names round-trip lower-cased.
        Assert.Equal("outlook.exe", AppBucketAllowlist.Bucket("Outlook.exe"));
        Assert.Equal("chrome.exe", AppBucketAllowlist.Bucket("CHROME.EXE"));
        Assert.Equal("code.exe", AppBucketAllowlist.Bucket("Code.exe"));

        // Unknown names collapse to "other".
        Assert.Equal("other", AppBucketAllowlist.Bucket("randomgame.exe"));
        Assert.Equal("other", AppBucketAllowlist.Bucket("My Custom App.exe"));
        Assert.Equal("other", AppBucketAllowlist.Bucket("malware.exe"));

        // Null / empty collapse to "other".
        Assert.Equal("other", AppBucketAllowlist.Bucket(null));
        Assert.Equal("other", AppBucketAllowlist.Bucket(string.Empty));
    }

    [Fact]
    public void PRD_Invariant2_NoTitleContentInEventClasses()
    {
        // Reflection scan over the five canonical event records — no property
        // name may match the forbidden tokens (case-sensitive check covers
        // the camelCase JSON shape; since records use PascalCase property
        // names this also covers them).
        var forbidden = new[] { "title", "url", "urlpath", "imagedata" };
        var allowlisted = new[] { "titleredacted" };  // boolean — counted in spec.md > SS-4.1 prohibited list

        var eventTypes = new[]
        {
            typeof(SnipCapturedEvent),
            typeof(RedactionRuleHitEvent),
            typeof(PipelineFailureEvent),
            typeof(LatencyEvent),
            typeof(UserFeedbackEvent),
        };

        foreach (var t in eventTypes)
        {
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var lowered = p.Name.ToLowerInvariant();
                if (allowlisted.Contains(lowered))
                {
                    continue;
                }

                foreach (var f in forbidden)
                {
                    Assert.False(
                        lowered.Contains(f),
                        $"Property {t.Name}.{p.Name} contains forbidden token '{f}' (PRD invariant 2).");
                }
            }
        }
    }

    [Fact]
    public void PRD_Invariant2_ContentLeakGrep_LocalCheck()
    {
        // Local equivalent of the CI grep — walks both telemetry folders
        // (Standalone may not exist, that's fine) and asserts zero hits
        // outside the allowlist.
        var repoRoot = FindRepoRoot();
        var folders = new[]
        {
            Path.Combine(repoRoot, "src", "SnipSnap.UI", "Telemetry"),
            Path.Combine(repoRoot, "src", "SnipSnap.Standalone", "Telemetry"),
        };

        var forbidden = new Regex(@"\b(title|Title|Url|UrlPath|imageData|ImageData)\b", RegexOptions.None);
        var allowlist = new Regex("titleRedacted|TitleRedacted|RedactionRulesFired|RulesFired|//", RegexOptions.None);

        var bad = new List<string>();
        foreach (var folder in folders)
        {
            if (!Directory.Exists(folder)) continue;
            foreach (var file in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
            {
                var lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    var line = lines[i];
                    if (allowlist.IsMatch(line)) continue;
                    if (forbidden.IsMatch(line))
                    {
                        bad.Add($"{file}:{i + 1}: {line}");
                    }
                }
            }
        }

        Assert.True(bad.Count == 0, $"Telemetry sources reference forbidden tokens:\n{string.Join("\n", bad)}");
    }

    private static string FindRepoRoot()
    {
        // Walk up from the test assembly looking for SnipSnap.sln.
        var dir = AppContext.BaseDirectory;
        for (int i = 0; i < 10 && !string.IsNullOrEmpty(dir); i++)
        {
            if (File.Exists(Path.Combine(dir, "SnipSnap.sln")))
            {
                return dir;
            }
            dir = Path.GetDirectoryName(dir) ?? string.Empty;
        }
        throw new InvalidOperationException("Could not locate repo root (SnipSnap.sln).");
    }
}
