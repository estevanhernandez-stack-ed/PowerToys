// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-1.4 — image-dims-vs-monitor-geometry heuristic.
using SnipSnap.Capture;
using SnipSnap.Schema;
using Xunit;

namespace SnipSnap.UnitTests;

public class SnipTypeDetector_Tests
{
    [Fact]
    public void Detect_ImageDimsExactMatchMonitor_ReturnsFullscreen()
    {
        var result = SnipTypeDetector.Detect(2560, 1440, "2560x1440+0+0");
        Assert.Equal(SnipType.Fullscreen, result);
    }

    [Fact]
    public void Detect_ImageDimsSmallerThanMonitor_ReturnsWindow()
    {
        var result = SnipTypeDetector.Detect(800, 600, "2560x1440+0+0");
        Assert.Equal(SnipType.Window, result);
    }

    [Fact]
    public void Detect_ImageDimsLargerThanMonitor_ReturnsUnknown()
    {
        // Multi-monitor span — heuristic can't be sure.
        var result = SnipTypeDetector.Detect(5120, 1440, "2560x1440+0+0");
        Assert.Equal(SnipType.Unknown, result);
    }

    [Fact]
    public void Detect_BogusGeometry_ReturnsUnknown()
    {
        var result = SnipTypeDetector.Detect(800, 600, "garbage");
        Assert.Equal(SnipType.Unknown, result);
    }

    [Fact]
    public void Detect_EmptyGeometry_ReturnsUnknown()
    {
        var result = SnipTypeDetector.Detect(800, 600, string.Empty);
        Assert.Equal(SnipType.Unknown, result);
    }

    [Fact]
    public void Detect_ZeroImageDims_ReturnsUnknown()
    {
        var result = SnipTypeDetector.Detect(0, 0, "2560x1440+0+0");
        Assert.Equal(SnipType.Unknown, result);
    }

    [Fact]
    public void TryParseGeometry_HappyPath_Parses()
    {
        var ok = SnipTypeDetector.TryParseGeometry("1920x1080+0+0", out var w, out var h);
        Assert.True(ok);
        Assert.Equal(1920, w);
        Assert.Equal(1080, h);
    }

    [Fact]
    public void TryParseGeometry_OffsetOnSecondaryMonitor_Parses()
    {
        var ok = SnipTypeDetector.TryParseGeometry("1920x1080+2560+0", out var w, out var h);
        Assert.True(ok);
        Assert.Equal(1920, w);
        Assert.Equal(1080, h);
    }
}
