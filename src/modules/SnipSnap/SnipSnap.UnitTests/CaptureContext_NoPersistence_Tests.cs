// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Cross-spec Invariants Verification (PRD invariant 5):
// "No on-disk vault of original titles." Reflection / source-scan check that
// no SnipSnap.Capture source file persists RawTitle to disk.
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace SnipSnap.UnitTests;

public class CaptureContext_NoPersistence_Tests
{
    [Fact]
    public void CaptureLib_DoesNotCallFileWrite_OrAppendAll_FromAnyRawTitleHandler()
    {
        var captureSourceDir = ResolveCaptureSourceDirectory();
        Assert.True(Directory.Exists(captureSourceDir), $"Could not locate SnipSnap.Capture source dir at {captureSourceDir}");

        var sourceFiles = Directory.GetFiles(captureSourceDir, "*.cs", SearchOption.AllDirectories)
            // Skip bin/obj output that may include generated reflection helpers.
            .Where(f => !f.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase)
                        && !f.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.NotEmpty(sourceFiles);

        // The pipeline persists a PNG (which is fine — that's the user's
        // file). What it MUST NOT do is write RawTitle to a separate vault,
        // log, or backing store. So we forbid these specific patterns:
        //   - File.WriteAllText / WriteAllLines / AppendAllText against a
        //     stream that includes RawTitle
        //   - StreamWriter / BinaryWriter constructed in any RawTitle-touching code path
        //
        // The only File.* APIs we should see in this lib are: File.Exists,
        // File.Move, File.OpenRead, File.Create (PngWriter inside Schema lib),
        // and Directory.* lifecycle. RawTitle should appear ONLY in
        // CaptureContext.cs (the record) and ScreenshotPipeline.cs (the
        // pipeline that immediately marshals it to RedactionPipeline).
        foreach (var path in sourceFiles)
        {
            var text = File.ReadAllText(path);

            // The forbidden APIs.
            var hasFileWriteAll = text.Contains("File.WriteAllText", StringComparison.Ordinal)
                                   || text.Contains("File.WriteAllBytes", StringComparison.Ordinal)
                                   || text.Contains("File.WriteAllLines", StringComparison.Ordinal);
            var hasFileAppend = text.Contains("File.AppendAllText", StringComparison.Ordinal)
                                || text.Contains("File.AppendAllLines", StringComparison.Ordinal);
            var hasStreamWriter = text.Contains("new StreamWriter", StringComparison.Ordinal);
            var hasBinaryWriter = text.Contains("new BinaryWriter", StringComparison.Ordinal);

            if (hasFileWriteAll || hasFileAppend || hasStreamWriter || hasBinaryWriter)
            {
                // The file uses one of these APIs. It MUST NOT also reference
                // RawTitle in the same file — that would be a vault.
                var hasRawTitle = text.Contains("RawTitle", StringComparison.Ordinal);
                Assert.False(hasRawTitle,
                    $"PRD invariant 5 violation: {Path.GetFileName(path)} contains RawTitle alongside a file-write API.");
            }
        }
    }

    [Fact]
    public void CaptureContext_RawTitle_NeverSerializedAsJson()
    {
        // Belt-and-suspenders: scan source files for JSON serialization of a
        // CaptureContext directly. If anyone ever writes
        // JsonSerializer.Serialize(captureContext), the RawTitle leaks.
        var captureSourceDir = ResolveCaptureSourceDirectory();
        var sourceFiles = Directory.GetFiles(captureSourceDir, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase)
                        && !f.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase));

        foreach (var path in sourceFiles)
        {
            var text = File.ReadAllText(path);
            // JsonSerializer.Serialize and System.Text.Json shouldn't appear
            // in this lib at all — it's a thin orchestration layer that
            // delegates to SnipSnap.Schema for serialization.
            Assert.DoesNotContain("JsonSerializer.Serialize", text, StringComparison.Ordinal);
        }
    }

    private static string ResolveCaptureSourceDirectory()
    {
        // Walk up from the test assembly's bin folder until we find src/SnipSnap.Capture.
        var current = AppContext.BaseDirectory;
        for (var i = 0; i < 8 && current is not null; i++)
        {
            var candidate = Path.Combine(current, "src", "SnipSnap.Capture");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            current = Directory.GetParent(current)?.FullName;
        }

        // Fallback: attempt the conventional standalone repo path.
        return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "SnipSnap.Capture"));
    }
}
