// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
using System.IO;
using System.Linq;
using SnipSnap.Schema;
using Xunit;

namespace SnipSnap.UnitTests;

public class PngWriter_Tests
{
    [Fact]
    public void WriteItxtChunks_AddsBothKeywords()
    {
        var path = Path.Combine(Path.GetTempPath(), $"snipsnap-test-{System.Guid.NewGuid():N}.png");
        File.WriteAllBytes(path, TestFixtures.OnePixelPng());
        try
        {
            var meta = TestFixtures.CanonicalMetadata();
            var xmp = XmpSerializer.Serialize(meta);
            var json = XmpSerializer.SerializeJsonProjection(meta);
            PngWriter.WriteItxtChunks(path, xmp, json);

            using var fs = File.OpenRead(path);
            var (_, chunks) = PngChunkReader.Read(fs);
            var itxts = chunks.Where(c => c.IsItxt).ToList();
            Assert.True(itxts.Count >= 2);

            var keywords = itxts.Select(c => ItxtChunk.TryParse(c)?.Keyword).ToList();
            Assert.Contains(PngWriter.KeywordXmp, keywords);
            Assert.Contains(PngWriter.KeywordSnipSnap, keywords);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void WriteItxtChunks_PreservesPreExistingItxt()
    {
        var path = Path.Combine(Path.GetTempPath(), $"snipsnap-test-{System.Guid.NewGuid():N}.png");
        // Build a PNG that already has an iTXt chunk Snipping Tool might have written.
        var (sig, chunks) = PngChunkReader.Read(new MemoryStream(TestFixtures.OnePixelPng()));
        var iend = chunks[^1];
        chunks.RemoveAt(chunks.Count - 1);
        chunks.Add(ItxtChunk.Build("PreservedKey", "preserved-value-from-snipping-tool"));
        chunks.Add(iend);
        using (var fs = File.Create(path))
        {
            PngChunkWriter.Write(fs, sig, chunks);
        }

        try
        {
            var meta = TestFixtures.CanonicalMetadata();
            PngWriter.WriteItxtChunks(
                path,
                XmpSerializer.Serialize(meta),
                XmpSerializer.SerializeJsonProjection(meta));

            var (_, after) = PngChunkReader.Read(path);
            var keywords = after.Where(c => c.IsItxt)
                .Select(c => ItxtChunk.TryParse(c)?.Keyword)
                .ToList();
            Assert.Contains("PreservedKey", keywords);
            Assert.Contains(PngWriter.KeywordXmp, keywords);
            Assert.Contains(PngWriter.KeywordSnipSnap, keywords);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void WriteItxtChunks_ReplacesExistingSnipSnapChunks_DoesNotDuplicate()
    {
        var path = Path.Combine(Path.GetTempPath(), $"snipsnap-test-{System.Guid.NewGuid():N}.png");
        File.WriteAllBytes(path, TestFixtures.OnePixelPng());
        try
        {
            var meta1 = TestFixtures.CanonicalMetadata();
            var meta2 = TestFixtures.RedactedMetadata();

            PngWriter.WriteItxtChunks(path, XmpSerializer.Serialize(meta1), XmpSerializer.SerializeJsonProjection(meta1));
            PngWriter.WriteItxtChunks(path, XmpSerializer.Serialize(meta2), XmpSerializer.SerializeJsonProjection(meta2));

            var (_, chunks) = PngChunkReader.Read(path);
            var snipKeywords = chunks
                .Where(c => c.IsItxt)
                .Select(c => ItxtChunk.TryParse(c)?.Keyword)
                .Where(k => k == PngWriter.KeywordXmp || k == PngWriter.KeywordSnipSnap)
                .ToList();
            Assert.Equal(2, snipKeywords.Count); // exactly one of each, not duplicated
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void WriteItxtChunks_DoesNotLoseFile_OnInvalidInput()
    {
        // PoC of atomic-write semantics: write to a non-PNG → throw → original file stays put.
        var path = Path.Combine(Path.GetTempPath(), $"snipsnap-test-bogus-{System.Guid.NewGuid():N}.png");
        File.WriteAllBytes(path, new byte[] { 0x00, 0x01, 0x02, 0x03 }); // not a PNG
        try
        {
            Assert.Throws<InvalidDataException>(() =>
                PngWriter.WriteItxtChunks(path, "<xmp/>", "{}"));

            // File still on disk.
            Assert.True(File.Exists(path));

            // No leftover temp files in the temp directory matching our pattern.
            var dir = Path.GetDirectoryName(path)!;
            var leftovers = Directory.EnumerateFiles(dir, $".{Path.GetFileName(path)}.tmp-*").ToList();
            Assert.Empty(leftovers);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
