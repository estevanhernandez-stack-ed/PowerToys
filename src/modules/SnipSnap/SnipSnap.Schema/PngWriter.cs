// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// PNG iTXt chunk writer. Preserves all existing chunks, replaces existing
// SnipSnap chunks if they're already there, writes atomically (temp file +
// File.Move overwrite). PoC reference: poc/snipsnap_poc.py:217-240.
using System;
using System.Collections.Generic;
using System.IO;

namespace SnipSnap.Schema;

public static class PngWriter
{
    public const string KeywordXmp = "XML:com.adobe.xmp";
    public const string KeywordSnipSnap = "SnipSnap:metadata";

    public static void WriteItxtChunks(string pngPath, string xmp, string jsonProjection)
    {
        if (string.IsNullOrEmpty(pngPath))
        {
            throw new ArgumentException("PNG path required.", nameof(pngPath));
        }

        var (signature, chunks) = PngChunkReader.Read(pngPath);
        var rebuilt = ReplaceSnipSnapChunks(chunks, xmp, jsonProjection);

        var directory = Path.GetDirectoryName(Path.GetFullPath(pngPath))!;
        var tempPath = Path.Combine(directory, $".{Path.GetFileName(pngPath)}.tmp-{Guid.NewGuid():N}");
        try
        {
            using (var fs = File.Create(tempPath))
            {
                PngChunkWriter.Write(fs, signature, rebuilt);
                fs.Flush(flushToDisk: true);
            }

            File.Move(tempPath, pngPath, overwrite: true);
        }
        catch
        {
            // Cleanup the temp file if anything blew up post-write.
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch (IOException)
                {
                    // best-effort cleanup; surface the original exception.
                }
            }

            throw;
        }
    }

    private static List<PngChunk> ReplaceSnipSnapChunks(List<PngChunk> existing, string xmp, string jsonProjection)
    {
        var output = new List<PngChunk>(existing.Count + 2);
        var sawIend = false;
        foreach (var chunk in existing)
        {
            if (chunk.IsItxt)
            {
                var parsed = ItxtChunk.TryParse(chunk);
                if (parsed.HasValue)
                {
                    var keyword = parsed.Value.Keyword;
                    if (keyword == KeywordXmp || keyword == KeywordSnipSnap)
                    {
                        // Skip — we'll rewrite below.
                        continue;
                    }
                }
            }

            if (chunk.Type == "IEND")
            {
                // Insert new chunks just before IEND.
                output.Add(ItxtChunk.Build(KeywordXmp, xmp));
                output.Add(ItxtChunk.Build(KeywordSnipSnap, jsonProjection));
                output.Add(chunk);
                sawIend = true;
            }
            else
            {
                output.Add(chunk);
            }
        }

        if (!sawIend)
        {
            throw new InvalidDataException("PNG missing IEND chunk.");
        }

        return output;
    }
}
