// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-1.4 — v0.1 fallback uses image dimensions
// against monitor geometry. v0.2 explores UI Automation against Snipping
// Tool's overlay (OS-7).
using System;
using System.Globalization;
using SnipSnap.Schema;

namespace SnipSnap.Capture;

/// <summary>
/// v0.1 snip-type heuristic. If the image dimensions exactly match the
/// monitor geometry, the snip is <see cref="SnipType.Fullscreen"/>; smaller
/// sizes are presumed <see cref="SnipType.Window"/>. Region snips are
/// indistinguishable from window snips without UI Automation against
/// Snipping Tool's overlay (deferred to v0.2 per OS-7) — when the heuristic
/// is ambiguous (e.g. the image dimensions don't fit either common case),
/// returns <see cref="SnipType.Unknown"/> and the pipeline appends
/// <c>pipeline_partial</c> to RulesFired.
/// </summary>
public static class SnipTypeDetector
{
    public static SnipType Detect(int imageWidth, int imageHeight, string monitorGeometry)
    {
        if (imageWidth <= 0 || imageHeight <= 0 || string.IsNullOrEmpty(monitorGeometry))
        {
            return SnipType.Unknown;
        }

        if (!TryParseGeometry(monitorGeometry, out var width, out var height))
        {
            return SnipType.Unknown;
        }

        if (imageWidth == width && imageHeight == height)
        {
            return SnipType.Fullscreen;
        }

        if (imageWidth < width && imageHeight < height)
        {
            return SnipType.Window;
        }

        // Image larger than the monitor — multi-mon span or off-by-one DPI rounding.
        // Don't pretend we know.
        return SnipType.Unknown;
    }

    /// <summary>Parse geometry strings of the form WIDTHxHEIGHT+X+Y. Returns
    /// false on any malformed input.</summary>
    internal static bool TryParseGeometry(string geometry, out int width, out int height)
    {
        width = 0;
        height = 0;
        var xIdx = geometry.IndexOf('x');
        if (xIdx <= 0)
        {
            return false;
        }

        var plusIdx = geometry.IndexOf('+', xIdx);
        if (plusIdx <= xIdx)
        {
            return false;
        }

        var widthSpan = geometry.AsSpan(0, xIdx);
        var heightSpan = geometry.AsSpan(xIdx + 1, plusIdx - xIdx - 1);

        if (!int.TryParse(widthSpan, NumberStyles.Integer, CultureInfo.InvariantCulture, out width))
        {
            return false;
        }

        if (!int.TryParse(heightSpan, NumberStyles.Integer, CultureInfo.InvariantCulture, out height))
        {
            return false;
        }

        return true;
    }
}
