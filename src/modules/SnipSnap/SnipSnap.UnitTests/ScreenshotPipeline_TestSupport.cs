// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Stubs / fixtures shared by ScreenshotPipeline test suites.
using System;
using System.Collections.Generic;
using System.IO;
using SnipSnap.Capture;
using SnipSnap.Redaction;

namespace SnipSnap.UnitTests;

/// <summary>
/// Stub <see cref="IPngWriter"/> that records calls and optionally throws on
/// invocation. Used to verify both the happy path (XMP arrived) and the
/// fail-closed path (writer threw → pipeline degraded).
/// </summary>
internal sealed class RecordingPngWriter : IPngWriter
{
    public sealed record WriteCall(string PngPath, string Xmp, string Json);

    public List<WriteCall> Calls { get; } = new();

    public Exception? ThrowOnWrite { get; set; }

    public void WriteItxtChunks(string pngPath, string xmp, string jsonProjection)
    {
        Calls.Add(new WriteCall(pngPath, xmp, jsonProjection));
        if (ThrowOnWrite is not null)
        {
            throw ThrowOnWrite;
        }
    }
}

/// <summary>
/// Captures redaction-pipeline log messages so tests can assert specific
/// fail-closed branches fired.
/// </summary>
internal sealed class CapturingLogger : IRedactionLogger
{
    public List<(string Message, Exception? Ex)> Warnings { get; } = new();

    public void Warn(string message, Exception? exception = null)
    {
        Warnings.Add((message, exception));
    }
}

/// <summary>RAII fixture that creates a unique temp directory and cleans it up.</summary>
internal sealed class TempDirectory : IDisposable
{
    public string Path { get; }

    public TempDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"snipsnap-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
        catch (IOException)
        {
            // best-effort
        }
    }
}
