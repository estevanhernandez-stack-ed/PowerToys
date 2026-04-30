// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Internal PNG chunk model + I/O. iTXt is the only chunk type SnipSnap writes;
// every other chunk is preserved verbatim. CRC32 per PNG spec section 5.5.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SnipSnap.Schema;

internal sealed record PngChunk(string Type, byte[] Data)
{
    public bool IsItxt => Type == "iTXt";
}

internal static class PngChunkReader
{
    private static readonly byte[] Signature = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };

    public static (byte[] Signature, List<PngChunk> Chunks) Read(string pngPath)
    {
        using var stream = File.OpenRead(pngPath);
        return Read(stream);
    }

    public static (byte[] Signature, List<PngChunk> Chunks) Read(Stream stream)
    {
        var sig = new byte[8];
        if (stream.Read(sig, 0, 8) != 8 || !sig.AsSpan().SequenceEqual(Signature))
        {
            throw new InvalidDataException("Not a PNG file (bad signature).");
        }

        var chunks = new List<PngChunk>();
        while (true)
        {
            var lenBytes = new byte[4];
            var read = stream.Read(lenBytes, 0, 4);
            if (read == 0)
            {
                break;
            }

            if (read != 4)
            {
                throw new InvalidDataException("Truncated PNG (length).");
            }

            var length = ReadUInt32BigEndian(lenBytes);
            var typeBytes = new byte[4];
            if (stream.Read(typeBytes, 0, 4) != 4)
            {
                throw new InvalidDataException("Truncated PNG (type).");
            }

            var type = Encoding.ASCII.GetString(typeBytes);
            var data = new byte[length];
            if (length > 0 && stream.Read(data, 0, (int)length) != length)
            {
                throw new InvalidDataException($"Truncated PNG ({type} data).");
            }

            var crcBytes = new byte[4];
            if (stream.Read(crcBytes, 0, 4) != 4)
            {
                throw new InvalidDataException($"Truncated PNG ({type} CRC).");
            }

            // CRC validated lazily — readers tolerant; writers regenerate.
            chunks.Add(new PngChunk(type, data));

            if (type == "IEND")
            {
                break;
            }
        }

        return (sig, chunks);
    }

    public static byte[] PngSignature() => (byte[])Signature.Clone();

    private static uint ReadUInt32BigEndian(byte[] buf)
    {
        return ((uint)buf[0] << 24) | ((uint)buf[1] << 16) | ((uint)buf[2] << 8) | buf[3];
    }
}

internal static class PngChunkWriter
{
    public static void Write(Stream stream, byte[] signature, IEnumerable<PngChunk> chunks)
    {
        stream.Write(signature, 0, signature.Length);
        foreach (var chunk in chunks)
        {
            WriteChunk(stream, chunk);
        }
    }

    public static void WriteChunk(Stream stream, PngChunk chunk)
    {
        var typeBytes = Encoding.ASCII.GetBytes(chunk.Type);
        if (typeBytes.Length != 4)
        {
            throw new ArgumentException($"PNG chunk type must be 4 ASCII bytes, got '{chunk.Type}'", nameof(chunk));
        }

        WriteUInt32BigEndian(stream, (uint)chunk.Data.Length);
        stream.Write(typeBytes, 0, 4);
        if (chunk.Data.Length > 0)
        {
            stream.Write(chunk.Data, 0, chunk.Data.Length);
        }

        var crc = Crc32.Compute(typeBytes, chunk.Data);
        WriteUInt32BigEndian(stream, crc);
    }

    private static void WriteUInt32BigEndian(Stream stream, uint value)
    {
        Span<byte> buf = stackalloc byte[4];
        buf[0] = (byte)(value >> 24);
        buf[1] = (byte)(value >> 16);
        buf[2] = (byte)(value >> 8);
        buf[3] = (byte)value;
        stream.Write(buf);
    }
}

internal static class Crc32
{
    private static readonly uint[] Table = BuildTable();

    public static uint Compute(byte[] type, byte[] data)
    {
        uint crc = 0xFFFFFFFFu;
        foreach (var b in type)
        {
            crc = Table[(crc ^ b) & 0xFFu] ^ (crc >> 8);
        }

        foreach (var b in data)
        {
            crc = Table[(crc ^ b) & 0xFFu] ^ (crc >> 8);
        }

        return crc ^ 0xFFFFFFFFu;
    }

    private static uint[] BuildTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}

internal static class ItxtChunk
{
    /// <summary>
    /// PNG spec 11.3.4.5: iTXt chunk layout.
    /// Keyword (1-79 bytes Latin-1) | 0x00 | CompressionFlag (1 byte) |
    /// CompressionMethod (1 byte) | LanguageTag (Latin-1 + 0x00) |
    /// TranslatedKeyword (UTF-8 + 0x00) | Text (UTF-8, no terminator).
    /// SnipSnap writes uncompressed iTXt with empty language tag and empty translated keyword.
    /// </summary>
    public static PngChunk Build(string keyword, string text)
    {
        var keywordBytes = Encoding.Latin1.GetBytes(keyword);
        if (keywordBytes.Length is < 1 or > 79)
        {
            throw new ArgumentException("iTXt keyword must be 1-79 Latin-1 bytes.", nameof(keyword));
        }

        var textBytes = Encoding.UTF8.GetBytes(text);
        var data = new byte[keywordBytes.Length + 1 + 1 + 1 + 0 + 1 + 0 + 1 + textBytes.Length];
        var i = 0;
        Buffer.BlockCopy(keywordBytes, 0, data, i, keywordBytes.Length);
        i += keywordBytes.Length;
        data[i++] = 0x00; // null separator
        data[i++] = 0x00; // compression flag (uncompressed)
        data[i++] = 0x00; // compression method
        data[i++] = 0x00; // language tag terminator (empty)
        data[i++] = 0x00; // translated keyword terminator (empty)
        Buffer.BlockCopy(textBytes, 0, data, i, textBytes.Length);
        return new PngChunk("iTXt", data);
    }

    public static (string Keyword, string Text)? TryParse(PngChunk chunk)
    {
        if (!chunk.IsItxt)
        {
            return null;
        }

        var data = chunk.Data;
        var nullIdx = Array.IndexOf(data, (byte)0);
        if (nullIdx < 1 || nullIdx > 79)
        {
            return null;
        }

        var keyword = Encoding.Latin1.GetString(data, 0, nullIdx);
        var i = nullIdx + 1;
        if (i + 1 >= data.Length)
        {
            return null;
        }

        var compressionFlag = data[i++];
        i++; // compression method byte; ignore — we don't decompress.
        if (compressionFlag != 0)
        {
            // Compressed iTXt — SnipSnap writes uncompressed; ignore others.
            return null;
        }

        // Skip language tag.
        var langEnd = Array.IndexOf(data, (byte)0, i);
        if (langEnd < 0)
        {
            return null;
        }

        i = langEnd + 1;

        // Skip translated keyword.
        var transEnd = Array.IndexOf(data, (byte)0, i);
        if (transEnd < 0)
        {
            return null;
        }

        i = transEnd + 1;

        var text = Encoding.UTF8.GetString(data, i, data.Length - i);
        return (keyword, text);
    }
}
