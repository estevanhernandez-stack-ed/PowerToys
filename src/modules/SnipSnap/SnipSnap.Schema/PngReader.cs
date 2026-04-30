// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// PNG iTXt chunk reader. Prefers the SnipSnap:metadata JSON projection (faster
// to parse, lossless w.r.t. the v1 schema); falls back to the canonical
// XML:com.adobe.xmp block if JSON is missing or malformed.
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace SnipSnap.Schema;

public static class PngReader
{
    public static bool TryReadSnipSnapMetadata(string pngPath, [NotNullWhen(true)] out SnipSnapMetadata? metadata)
    {
        metadata = null;
        if (!File.Exists(pngPath))
        {
            return false;
        }

        try
        {
            var (_, chunks) = PngChunkReader.Read(pngPath);
            string? jsonText = null;
            string? xmpText = null;
            foreach (var chunk in chunks)
            {
                if (!chunk.IsItxt)
                {
                    continue;
                }

                var parsed = ItxtChunk.TryParse(chunk);
                if (parsed is null)
                {
                    continue;
                }

                switch (parsed.Value.Keyword)
                {
                    case PngWriter.KeywordSnipSnap:
                        jsonText = parsed.Value.Text;
                        break;
                    case PngWriter.KeywordXmp:
                        xmpText = parsed.Value.Text;
                        break;
                }
            }

            if (jsonText is not null && XmpDeserializer.TryDeserializeJsonProjection(jsonText, out metadata))
            {
                return true;
            }

            if (xmpText is not null && XmpDeserializer.TryDeserialize(xmpText, out metadata))
            {
                return true;
            }

            return false;
        }
        catch (InvalidDataException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
