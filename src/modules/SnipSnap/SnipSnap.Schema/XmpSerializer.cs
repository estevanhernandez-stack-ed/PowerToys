// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// XMP RDF/XML + JSON projection serializer. Both projections carry the same
// frozen v1 fields (metadata-schema.md). XMP is canonical (ExifTool / Adobe);
// JSON is a convenience for tools that don't speak XMP.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SnipSnap.Schema;

public static class XmpSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string Serialize(SnipSnapMetadata metadata)
    {
        var sb = new StringBuilder();
        sb.Append("<?xpacket begin=\"﻿\" id=\"W5M0MpCehiHzreSzNTczkc9d\"?>\n");
        sb.Append("<x:xmpmeta xmlns:x=\"adobe:ns:meta/\">\n");
        sb.Append("  <rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\">\n");
        sb.Append("    <rdf:Description rdf:about=\"\"\n");
        sb.Append(CultureInfo.InvariantCulture, $"        xmlns:snip=\"{SnipSnapMetadata.SchemaNamespace}\">\n");

        AppendElement(sb, "snip:schemaVersion", metadata.SchemaVersion);
        AppendElement(sb, "snip:capturedAt", metadata.CapturedAt.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture));
        AppendElement(sb, "snip:captureTool", metadata.CaptureTool);
        AppendElement(sb, "snip:snipType", SnipTypeToWire(metadata.SnipType));

        sb.Append("      <snip:app>\n");
        sb.Append("        <rdf:Description>\n");
        AppendElement(sb, "          <snip:processName", metadata.App.ProcessName, closeTag: "</snip:processName>\n");
        AppendElement(sb, "          <snip:processPath", metadata.App.ProcessPath, closeTag: "</snip:processPath>\n");
        if (metadata.App.WindowClass is not null)
        {
            AppendElement(sb, "          <snip:windowClass", metadata.App.WindowClass, closeTag: "</snip:windowClass>\n");
        }

        sb.Append("        </rdf:Description>\n");
        sb.Append("      </snip:app>\n");

        sb.Append("      <snip:window>\n");
        sb.Append("        <rdf:Description>\n");
        AppendElement(sb, "          <snip:title", metadata.Window.Title, closeTag: "</snip:title>\n");
        AppendElement(sb, "          <snip:titleRedacted", metadata.Window.TitleRedacted ? "true" : "false", closeTag: "</snip:titleRedacted>\n");
        sb.Append("          <snip:redactionRulesFired>\n");
        sb.Append("            <rdf:Seq>\n");
        foreach (var rule in metadata.Window.RedactionRulesFired)
        {
            sb.Append(CultureInfo.InvariantCulture, $"              <rdf:li>{XmlEscape(rule)}</rdf:li>\n");
        }

        sb.Append("            </rdf:Seq>\n");
        sb.Append("          </snip:redactionRulesFired>\n");
        sb.Append("        </rdf:Description>\n");
        sb.Append("      </snip:window>\n");

        if (metadata.Source is not null)
        {
            sb.Append("      <snip:source>\n");
            sb.Append("        <rdf:Description>\n");
            if (metadata.Source.UrlOrigin is not null)
            {
                AppendElement(sb, "          <snip:urlOrigin", metadata.Source.UrlOrigin, closeTag: "</snip:urlOrigin>\n");
            }

            sb.Append("        </rdf:Description>\n");
            sb.Append("      </snip:source>\n");
        }

        sb.Append("      <snip:monitor>\n");
        sb.Append("        <rdf:Description>\n");
        AppendElement(sb, "          <snip:index", metadata.Monitor.Index.ToString(CultureInfo.InvariantCulture), closeTag: "</snip:index>\n");
        AppendElement(sb, "          <snip:dpiScale", metadata.Monitor.DpiScale.ToString("0.0##", CultureInfo.InvariantCulture), closeTag: "</snip:dpiScale>\n");
        AppendElement(sb, "          <snip:geometry", metadata.Monitor.Geometry, closeTag: "</snip:geometry>\n");
        sb.Append("        </rdf:Description>\n");
        sb.Append("      </snip:monitor>\n");

        sb.Append("    </rdf:Description>\n");
        sb.Append("  </rdf:RDF>\n");
        sb.Append("</x:xmpmeta>\n");
        sb.Append("<?xpacket end=\"w\"?>");
        return sb.ToString();
    }

    public static string SerializeJsonProjection(SnipSnapMetadata metadata)
    {
        var rules = new JsonArray();
        foreach (var rule in metadata.Window.RedactionRulesFired)
        {
            rules.Add(rule);
        }

        var window = new JsonObject
        {
            ["title"] = metadata.Window.Title,
            ["titleRedacted"] = metadata.Window.TitleRedacted,
            ["redactionRulesFired"] = rules,
        };

        var app = new JsonObject
        {
            ["processName"] = metadata.App.ProcessName,
            ["processPath"] = metadata.App.ProcessPath,
        };

        if (metadata.App.WindowClass is not null)
        {
            app["windowClass"] = metadata.App.WindowClass;
        }

        var source = new JsonObject
        {
            ["urlOrigin"] = metadata.Source?.UrlOrigin,
        };

        var monitor = new JsonObject
        {
            ["index"] = metadata.Monitor.Index,
            ["dpiScale"] = metadata.Monitor.DpiScale,
            ["geometry"] = metadata.Monitor.Geometry,
        };

        var root = new JsonObject
        {
            ["schemaVersion"] = metadata.SchemaVersion,
            ["capturedAt"] = metadata.CapturedAt.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
            ["captureTool"] = metadata.CaptureTool,
            ["snipType"] = SnipTypeToWire(metadata.SnipType),
            ["app"] = app,
            ["window"] = window,
            ["source"] = source,
            ["monitor"] = monitor,
        };

        return root.ToJsonString(JsonOptions);
    }

    internal static string SnipTypeToWire(SnipType type) => type switch
    {
        SnipType.Region => "region",
        SnipType.Window => "window",
        SnipType.Fullscreen => "fullscreen",
        SnipType.Unknown => "unknown",
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };

    internal static SnipType WireToSnipType(string wire) => wire switch
    {
        "region" => SnipType.Region,
        "window" => SnipType.Window,
        "fullscreen" => SnipType.Fullscreen,
        _ => SnipType.Unknown,
    };

    internal static string XmlEscape(string value) =>
        value
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal)
            .Replace("'", "&apos;", StringComparison.Ordinal);

    private static void AppendElement(StringBuilder sb, string elementName, string value)
    {
        sb.Append(CultureInfo.InvariantCulture, $"      <{elementName}>{XmlEscape(value)}</{elementName}>\n");
    }

    private static void AppendElement(StringBuilder sb, string openTag, string value, string closeTag)
    {
        sb.Append(openTag);
        sb.Append('>');
        sb.Append(XmlEscape(value));
        sb.Append(closeTag);
    }
}
