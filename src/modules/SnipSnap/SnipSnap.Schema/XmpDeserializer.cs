// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// XMP RDF/XML + JSON projection deserializer. Companion to XmpSerializer.
// Try* shape — never throws on malformed input; returns false + null.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml;
using System.Xml.Linq;

namespace SnipSnap.Schema;

public static class XmpDeserializer
{
    private static readonly XNamespace SnipNs = SnipSnapMetadata.SchemaNamespace;
    private static readonly XNamespace RdfNs = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";

    public static bool TryDeserialize(string xmp, [NotNullWhen(true)] out SnipSnapMetadata? metadata)
    {
        metadata = null;
        if (string.IsNullOrWhiteSpace(xmp))
        {
            return false;
        }

        try
        {
            // Strip the xpacket processing instructions; XDocument doesn't love
            // bare <?xpacket ?> wrappers around the root.
            var trimmed = StripXpacket(xmp);
            var doc = XDocument.Parse(trimmed, LoadOptions.PreserveWhitespace);
            var description = doc.Descendants(RdfNs + "Description")
                .FirstOrDefault(d => d.Element(SnipNs + "schemaVersion") is not null);
            if (description is null)
            {
                return false;
            }

            var schemaVersion = description.Element(SnipNs + "schemaVersion")?.Value;
            var capturedAtRaw = description.Element(SnipNs + "capturedAt")?.Value;
            var captureTool = description.Element(SnipNs + "captureTool")?.Value;
            var snipTypeRaw = description.Element(SnipNs + "snipType")?.Value;

            if (schemaVersion is null || capturedAtRaw is null || captureTool is null || snipTypeRaw is null)
            {
                return false;
            }

            if (!DateTimeOffset.TryParse(capturedAtRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var capturedAt))
            {
                return false;
            }

            var appDesc = description.Element(SnipNs + "app")?.Element(RdfNs + "Description");
            var windowDesc = description.Element(SnipNs + "window")?.Element(RdfNs + "Description");
            var monitorDesc = description.Element(SnipNs + "monitor")?.Element(RdfNs + "Description");
            if (appDesc is null || windowDesc is null || monitorDesc is null)
            {
                return false;
            }

            var processName = appDesc.Element(SnipNs + "processName")?.Value;
            var processPath = appDesc.Element(SnipNs + "processPath")?.Value;
            if (processName is null || processPath is null)
            {
                return false;
            }

            var app = new AppRecord
            {
                ProcessName = processName,
                ProcessPath = processPath,
                WindowClass = appDesc.Element(SnipNs + "windowClass")?.Value,
            };

            var rules = new List<string>();
            var seq = windowDesc.Element(SnipNs + "redactionRulesFired")?.Element(RdfNs + "Seq");
            if (seq is not null)
            {
                foreach (var li in seq.Elements(RdfNs + "li"))
                {
                    rules.Add(li.Value);
                }
            }

            var titleRedactedRaw = windowDesc.Element(SnipNs + "titleRedacted")?.Value;
            var window = new WindowRecord
            {
                Title = windowDesc.Element(SnipNs + "title")?.Value ?? string.Empty,
                TitleRedacted = string.Equals(titleRedactedRaw, "true", StringComparison.OrdinalIgnoreCase),
                RedactionRulesFired = rules,
            };

            SourceRecord? source = null;
            var sourceDesc = description.Element(SnipNs + "source")?.Element(RdfNs + "Description");
            if (sourceDesc is not null)
            {
                source = new SourceRecord
                {
                    UrlOrigin = sourceDesc.Element(SnipNs + "urlOrigin")?.Value,
                };
            }

            var indexRaw = monitorDesc.Element(SnipNs + "index")?.Value;
            var dpiRaw = monitorDesc.Element(SnipNs + "dpiScale")?.Value;
            var geometry = monitorDesc.Element(SnipNs + "geometry")?.Value;
            if (indexRaw is null || dpiRaw is null || geometry is null)
            {
                return false;
            }

            var monitor = new MonitorRecord
            {
                Index = int.Parse(indexRaw, CultureInfo.InvariantCulture),
                DpiScale = double.Parse(dpiRaw, CultureInfo.InvariantCulture),
                Geometry = geometry,
            };

            metadata = new SnipSnapMetadata
            {
                SchemaVersion = schemaVersion,
                CapturedAt = capturedAt,
                CaptureTool = captureTool,
                SnipType = XmpSerializer.WireToSnipType(snipTypeRaw),
                App = app,
                Window = window,
                Source = source,
                Monitor = monitor,
            };
            return true;
        }
        catch (XmlException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public static bool TryDeserializeJsonProjection(string json, [NotNullWhen(true)] out SnipSnapMetadata? metadata)
    {
        metadata = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            if (JsonNode.Parse(json) is not JsonObject root)
            {
                return false;
            }

            var schemaVersion = root["schemaVersion"]?.GetValue<string>();
            var capturedAtRaw = root["capturedAt"]?.GetValue<string>();
            var captureTool = root["captureTool"]?.GetValue<string>();
            var snipTypeRaw = root["snipType"]?.GetValue<string>();
            if (schemaVersion is null || capturedAtRaw is null || captureTool is null || snipTypeRaw is null)
            {
                return false;
            }

            if (!DateTimeOffset.TryParse(capturedAtRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var capturedAt))
            {
                return false;
            }

            if (root["app"] is not JsonObject appNode ||
                root["window"] is not JsonObject windowNode ||
                root["monitor"] is not JsonObject monitorNode)
            {
                return false;
            }

            var processName = appNode["processName"]?.GetValue<string>();
            var processPath = appNode["processPath"]?.GetValue<string>();
            if (processName is null || processPath is null)
            {
                return false;
            }

            var app = new AppRecord
            {
                ProcessName = processName,
                ProcessPath = processPath,
                WindowClass = appNode["windowClass"]?.GetValue<string>(),
            };

            var rules = new List<string>();
            if (windowNode["redactionRulesFired"] is JsonArray rulesArray)
            {
                foreach (var node in rulesArray)
                {
                    if (node is not null)
                    {
                        rules.Add(node.GetValue<string>());
                    }
                }
            }

            var window = new WindowRecord
            {
                Title = windowNode["title"]?.GetValue<string>() ?? string.Empty,
                TitleRedacted = windowNode["titleRedacted"]?.GetValue<bool>() ?? false,
                RedactionRulesFired = rules,
            };

            SourceRecord? source = null;
            if (root["source"] is JsonObject sourceNode)
            {
                var urlOrigin = sourceNode["urlOrigin"];
                source = new SourceRecord
                {
                    UrlOrigin = urlOrigin is null || urlOrigin.GetValueKind() == JsonValueKind.Null
                        ? null
                        : urlOrigin.GetValue<string>(),
                };
            }

            var monitor = new MonitorRecord
            {
                Index = monitorNode["index"]?.GetValue<int>() ?? 0,
                DpiScale = monitorNode["dpiScale"]?.GetValue<double>() ?? 1.0,
                Geometry = monitorNode["geometry"]?.GetValue<string>() ?? string.Empty,
            };

            metadata = new SnipSnapMetadata
            {
                SchemaVersion = schemaVersion,
                CapturedAt = capturedAt,
                CaptureTool = captureTool,
                SnipType = XmpSerializer.WireToSnipType(snipTypeRaw),
                App = app,
                Window = window,
                Source = source,
                Monitor = monitor,
            };
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static string StripXpacket(string xmp)
    {
        var start = xmp.IndexOf("<x:xmpmeta", StringComparison.Ordinal);
        var end = xmp.LastIndexOf("</x:xmpmeta>", StringComparison.Ordinal);
        if (start < 0 || end < 0)
        {
            return xmp;
        }

        return xmp.Substring(start, (end - start) + "</x:xmpmeta>".Length);
    }
}
