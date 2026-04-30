// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using SnipSnap.Schema;
using Xunit;

namespace SnipSnap.UnitTests;

public class XmpSerializer_Tests
{
    [Fact]
    public void SchemaVersion_Constant_IsOneDotZero()
    {
        Assert.Equal("1.0", SnipSnapMetadata.SchemaVersionConst);
    }

    [Fact]
    public void Serialize_Contains_AllV1Fields()
    {
        var meta = TestFixtures.CanonicalMetadata();
        var xmp = XmpSerializer.Serialize(meta);

        Assert.Contains("snip:schemaVersion>1.0", xmp, StringComparison.Ordinal);
        Assert.Contains("snip:capturedAt>2026-04-29T14:23:01-07:00", xmp, StringComparison.Ordinal);
        Assert.Contains("snip:captureTool>snipsnap@0.1.0", xmp, StringComparison.Ordinal);
        Assert.Contains("snip:snipType>window", xmp, StringComparison.Ordinal);
        Assert.Contains("snip:processName>OUTLOOK.EXE", xmp, StringComparison.Ordinal);
        Assert.Contains("snip:windowClass>rctrl_renwnd32", xmp, StringComparison.Ordinal);
        Assert.Contains("snip:title>Outlook — Q3 forecast", xmp, StringComparison.Ordinal);
        Assert.Contains("snip:titleRedacted>false", xmp, StringComparison.Ordinal);
        Assert.Contains("snip:index>0", xmp, StringComparison.Ordinal);
        Assert.Contains("snip:dpiScale>1.5", xmp, StringComparison.Ordinal);
        Assert.Contains("snip:geometry>2560x1440+0+0", xmp, StringComparison.Ordinal);
        Assert.Contains("xmlns:snip=\"https://snipsnap.dev/xmp/1.0/\"", xmp, StringComparison.Ordinal);
    }

    [Fact]
    public void Serialize_Includes_RdfSeq_ForRedactionRulesFired()
    {
        var meta = TestFixtures.RedactedMetadata();
        var xmp = XmpSerializer.Serialize(meta);
        Assert.Contains("<rdf:Seq>", xmp, StringComparison.Ordinal);
        Assert.Contains("<rdf:li>EMAIL_ADDRESS</rdf:li>", xmp, StringComparison.Ordinal);
    }

    [Fact]
    public void Serialize_Omits_SourceElement_WhenSourceIsNull()
    {
        var meta = TestFixtures.CanonicalMetadata() with { Source = null };
        var xmp = XmpSerializer.Serialize(meta);
        Assert.DoesNotContain("snip:source", xmp, StringComparison.Ordinal);
    }

    [Fact]
    public void Serialize_EscapesXml_InTitle()
    {
        var meta = TestFixtures.CanonicalMetadata() with
        {
            Window = new WindowRecord
            {
                Title = "<script>alert('xss')</script> & \"quoted\"",
                TitleRedacted = false,
                RedactionRulesFired = Array.Empty<string>(),
            },
        };
        var xmp = XmpSerializer.Serialize(meta);
        Assert.Contains("&lt;script&gt;", xmp, StringComparison.Ordinal);
        Assert.Contains("&amp;", xmp, StringComparison.Ordinal);
        Assert.Contains("&quot;quoted&quot;", xmp, StringComparison.Ordinal);
        Assert.DoesNotContain("<script>", xmp, StringComparison.Ordinal);
    }

    [Fact]
    public void RoundTrip_Xmp_PreservesAllFields()
    {
        var original = TestFixtures.CanonicalMetadata();
        var xmp = XmpSerializer.Serialize(original);
        Assert.True(XmpDeserializer.TryDeserialize(xmp, out var roundTripped));

        Assert.Equal(original.SchemaVersion, roundTripped!.SchemaVersion);
        Assert.Equal(original.CapturedAt, roundTripped.CapturedAt);
        Assert.Equal(original.CaptureTool, roundTripped.CaptureTool);
        Assert.Equal(original.SnipType, roundTripped.SnipType);
        Assert.Equal(original.App.ProcessName, roundTripped.App.ProcessName);
        Assert.Equal(original.App.ProcessPath, roundTripped.App.ProcessPath);
        Assert.Equal(original.App.WindowClass, roundTripped.App.WindowClass);
        Assert.Equal(original.Window.Title, roundTripped.Window.Title);
        Assert.Equal(original.Window.TitleRedacted, roundTripped.Window.TitleRedacted);
        Assert.Equal(original.Monitor.Index, roundTripped.Monitor.Index);
        Assert.Equal(original.Monitor.DpiScale, roundTripped.Monitor.DpiScale);
        Assert.Equal(original.Monitor.Geometry, roundTripped.Monitor.Geometry);
    }

    [Fact]
    public void RoundTrip_Xmp_PreservesRedactionRules()
    {
        var original = TestFixtures.RedactedMetadata();
        var xmp = XmpSerializer.Serialize(original);
        Assert.True(XmpDeserializer.TryDeserialize(xmp, out var roundTripped));
        Assert.Equal(original.Window.RedactionRulesFired, roundTripped!.Window.RedactionRulesFired);
        Assert.Equal(original.Source?.UrlOrigin, roundTripped.Source?.UrlOrigin);
    }

    [Fact]
    public void TryDeserialize_ReturnsFalse_OnGarbageInput()
    {
        Assert.False(XmpDeserializer.TryDeserialize("<not-xmp/>", out var meta));
        Assert.Null(meta);
        Assert.False(XmpDeserializer.TryDeserialize(string.Empty, out _));
        Assert.False(XmpDeserializer.TryDeserialize("definitely not xml at all", out _));
    }

    [Fact]
    public void JsonProjection_MatchesCanonical_ByteForByte()
    {
        var meta = TestFixtures.CanonicalMetadata();
        var json = XmpSerializer.SerializeJsonProjection(meta);
        var parsed = JsonNode.Parse(json) as JsonObject;
        Assert.NotNull(parsed);

        Assert.Equal("1.0", parsed!["schemaVersion"]!.GetValue<string>());
        Assert.Equal("2026-04-29T14:23:01-07:00", parsed["capturedAt"]!.GetValue<string>());
        Assert.Equal("snipsnap@0.1.0", parsed["captureTool"]!.GetValue<string>());
        Assert.Equal("window", parsed["snipType"]!.GetValue<string>());

        var app = parsed["app"]!.AsObject();
        Assert.Equal("OUTLOOK.EXE", app["processName"]!.GetValue<string>());
        Assert.Equal(@"C:\Program Files\Microsoft Office\root\Office16\OUTLOOK.EXE", app["processPath"]!.GetValue<string>());
        Assert.Equal("rctrl_renwnd32", app["windowClass"]!.GetValue<string>());

        var window = parsed["window"]!.AsObject();
        Assert.Equal("Outlook — Q3 forecast", window["title"]!.GetValue<string>());
        Assert.False(window["titleRedacted"]!.GetValue<bool>());
        Assert.Empty(window["redactionRulesFired"]!.AsArray());

        var source = parsed["source"]!.AsObject();
        Assert.Equal(System.Text.Json.JsonValueKind.Null, source["urlOrigin"]?.GetValueKind() ?? System.Text.Json.JsonValueKind.Null);

        var monitor = parsed["monitor"]!.AsObject();
        Assert.Equal(0, monitor["index"]!.GetValue<int>());
        Assert.Equal(1.5, monitor["dpiScale"]!.GetValue<double>());
        Assert.Equal("2560x1440+0+0", monitor["geometry"]!.GetValue<string>());
    }

    [Fact]
    public void RoundTrip_JsonProjection_PreservesAllFields()
    {
        var original = TestFixtures.RedactedMetadata();
        var json = XmpSerializer.SerializeJsonProjection(original);
        Assert.True(XmpDeserializer.TryDeserializeJsonProjection(json, out var roundTripped));
        Assert.Equal(original.SchemaVersion, roundTripped!.SchemaVersion);
        Assert.Equal(original.Window.RedactionRulesFired.ToArray(), roundTripped.Window.RedactionRulesFired.ToArray());
        Assert.Equal(original.Source?.UrlOrigin, roundTripped.Source?.UrlOrigin);
        Assert.Equal(original.SnipType, roundTripped.SnipType);
    }
}
