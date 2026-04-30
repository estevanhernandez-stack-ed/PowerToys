// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using SnipSnap.Schema;

namespace SnipSnap.UnitTests;

internal static class TestFixtures
{
    /// <summary>Matches the canonical example in metadata-schema.md lines 14-37.</summary>
    public static SnipSnapMetadata CanonicalMetadata() => new()
    {
        SchemaVersion = SnipSnapMetadata.SchemaVersionConst,
        CapturedAt = DateTimeOffset.Parse("2026-04-29T14:23:01-07:00", System.Globalization.CultureInfo.InvariantCulture),
        CaptureTool = SnipSnapMetadata.CaptureToolDefault,
        SnipType = SnipType.Window,
        App = new AppRecord
        {
            ProcessName = "OUTLOOK.EXE",
            ProcessPath = @"C:\Program Files\Microsoft Office\root\Office16\OUTLOOK.EXE",
            WindowClass = "rctrl_renwnd32",
        },
        Window = new WindowRecord
        {
            Title = "Outlook — Q3 forecast",
            TitleRedacted = false,
            RedactionRulesFired = Array.Empty<string>(),
        },
        Source = new SourceRecord { UrlOrigin = null },
        Monitor = new MonitorRecord
        {
            Index = 0,
            DpiScale = 1.5,
            Geometry = "2560x1440+0+0",
        },
    };

    public static SnipSnapMetadata RedactedMetadata() => new()
    {
        SchemaVersion = SnipSnapMetadata.SchemaVersionConst,
        CapturedAt = DateTimeOffset.Parse("2026-04-29T20:14:01-05:00", System.Globalization.CultureInfo.InvariantCulture),
        CaptureTool = SnipSnapMetadata.CaptureToolDefault,
        SnipType = SnipType.Region,
        App = new AppRecord
        {
            ProcessName = "chrome.exe",
            ProcessPath = @"C:\Program Files\Google\Chrome\Application\chrome.exe",
            WindowClass = null,
        },
        Window = new WindowRecord
        {
            Title = "Inbox - [REDACTED] - Gmail",
            TitleRedacted = true,
            RedactionRulesFired = new List<string> { "EMAIL_ADDRESS" },
        },
        Source = new SourceRecord { UrlOrigin = "https://mail.google.com" },
        Monitor = new MonitorRecord
        {
            Index = 1,
            DpiScale = 1.0,
            Geometry = "1920x1080+2560+0",
        },
    };

    /// <summary>Real 1x1 PNG fixture, generated via System.Drawing so chunk-level
    /// readers see a well-formed file (length + CRC + IDAT actually decode).</summary>
    public static byte[] OnePixelPng()
    {
        using var bmp = new System.Drawing.Bitmap(1, 1);
        bmp.SetPixel(0, 0, System.Drawing.Color.White);
        using var ms = new System.IO.MemoryStream();
        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        return ms.ToArray();
    }
}
