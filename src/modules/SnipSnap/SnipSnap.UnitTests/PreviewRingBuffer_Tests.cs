// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// PreviewRingBuffer coverage per spec.md SS-2.5 + Story 2.4.
using System;
using SnipSnap.Redaction;
using Xunit;

namespace SnipSnap.UnitTests;

public class PreviewRingBuffer_Tests
{
    private static RedactionResult Result(string title) =>
        new(title, true, new[] { "EMAIL_ADDRESS" });

    [Fact]
    public void Add_RespectsCapacity_KeepingMostRecent()
    {
        using var buf = new PreviewRingBuffer(capacity: 10);
        for (var i = 0; i < 15; i++)
        {
            buf.Add($"original {i}", Result($"redacted {i}"));
        }

        var snap = buf.Snapshot();
        Assert.Equal(10, snap.Count);
        // Oldest preserved is original 5; newest is original 14.
        Assert.Equal("original 5", snap[0].Original);
        Assert.Equal("original 14", snap[^1].Original);
    }

    [Fact]
    public void Snapshot_ReturnsDefensiveCopy()
    {
        using var buf = new PreviewRingBuffer(capacity: 5);
        buf.Add("a", Result("a*"));
        buf.Add("b", Result("b*"));

        var first = buf.Snapshot();
        Assert.Equal(2, first.Count);

        // Mutate the buffer; the previous snapshot must NOT see the new item.
        buf.Add("c", Result("c*"));
        Assert.Equal(2, first.Count);
        Assert.Equal(3, buf.Snapshot().Count);
    }

    [Fact]
    public void Dispose_ClearsBuffer_AndIgnoresFurtherAdds()
    {
        var buf = new PreviewRingBuffer(capacity: 4);
        buf.Add("a", Result("a*"));
        buf.Add("b", Result("b*"));

        buf.Dispose();

        Assert.Empty(buf.Snapshot());

        // Add post-dispose is a no-op.
        buf.Add("c", Result("c*"));
        Assert.Empty(buf.Snapshot());

        // Dispose is idempotent.
        buf.Dispose();
    }

    [Fact]
    public void Constructor_RejectsNonPositiveCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PreviewRingBuffer(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PreviewRingBuffer(-3));
    }

    [Fact]
    public void DefaultCapacity_IsTen()
    {
        // Story 2.4 — last 10 originals.
        using var buf = new PreviewRingBuffer();
        for (var i = 0; i < 25; i++)
        {
            buf.Add($"o{i}", Result($"r{i}"));
        }

        Assert.Equal(10, buf.Snapshot().Count);
    }
}
