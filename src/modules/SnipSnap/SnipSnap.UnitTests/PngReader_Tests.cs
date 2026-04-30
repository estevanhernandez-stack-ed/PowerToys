// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
using System.IO;
using SnipSnap.Schema;
using Xunit;

namespace SnipSnap.UnitTests;

public class PngReader_Tests
{
    [Fact]
    public void RoundTrip_ViaWriterAndReader_PreservesMetadata()
    {
        var path = Path.Combine(Path.GetTempPath(), $"snipsnap-roundtrip-{System.Guid.NewGuid():N}.png");
        File.WriteAllBytes(path, TestFixtures.OnePixelPng());
        try
        {
            var original = TestFixtures.RedactedMetadata();
            PngWriter.WriteItxtChunks(
                path,
                XmpSerializer.Serialize(original),
                XmpSerializer.SerializeJsonProjection(original));

            Assert.True(PngReader.TryReadSnipSnapMetadata(path, out var read));
            Assert.Equal(original.SchemaVersion, read!.SchemaVersion);
            Assert.Equal(original.SnipType, read.SnipType);
            Assert.Equal(original.App.ProcessName, read.App.ProcessName);
            Assert.Equal(original.Window.Title, read.Window.Title);
            Assert.Equal(original.Window.TitleRedacted, read.Window.TitleRedacted);
            Assert.Equal(original.Source?.UrlOrigin, read.Source?.UrlOrigin);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void TryRead_ReturnsFalse_WhenNoSnipSnapChunks()
    {
        var path = Path.Combine(Path.GetTempPath(), $"snipsnap-empty-{System.Guid.NewGuid():N}.png");
        File.WriteAllBytes(path, TestFixtures.OnePixelPng());
        try
        {
            Assert.False(PngReader.TryReadSnipSnapMetadata(path, out var meta));
            Assert.Null(meta);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void TryRead_ReturnsFalse_OnNonExistentFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"definitely-not-here-{System.Guid.NewGuid():N}.png");
        Assert.False(PngReader.TryReadSnipSnapMetadata(path, out var meta));
        Assert.Null(meta);
    }
}
