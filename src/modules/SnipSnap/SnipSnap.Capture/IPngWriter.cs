// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Thin shim over SnipSnap.Schema.PngWriter so the orchestration pipeline can
// be unit-tested with a stub that captures iTXt write calls and / or simulates
// failures (KTD-5 fail-closed coverage).
using SnipSnap.Schema;

namespace SnipSnap.Capture;

/// <summary>
/// Abstracts the PNG iTXt writer so unit tests can mock it. Real
/// implementations delegate to <see cref="PngWriter.WriteItxtChunks"/>.
/// </summary>
public interface IPngWriter
{
    /// <summary>
    /// Write the XMP block (canonical) and JSON projection (convenience) as
    /// iTXt chunks into <paramref name="pngPath"/>, preserving any pre-existing
    /// iTXt chunks. Atomic — partial failures don't corrupt the source PNG.
    /// </summary>
    void WriteItxtChunks(string pngPath, string xmp, string jsonProjection);
}

/// <summary>
/// Production adapter: forwards every call to
/// <see cref="PngWriter.WriteItxtChunks"/>. The pipeline DI wires this in
/// when running under the standalone host (item 8) or PowerToys runner
/// (item 7).
/// </summary>
public sealed class PngWriterAdapter : IPngWriter
{
    public void WriteItxtChunks(string pngPath, string xmp, string jsonProjection)
    {
        PngWriter.WriteItxtChunks(pngPath, xmp, jsonProjection);
    }
}
