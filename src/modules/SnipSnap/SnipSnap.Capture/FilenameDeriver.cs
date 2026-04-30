// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-1.5 (Filename derivation). PoC reference:
// poc/snipsnap_poc.py:148-168. Story 1.2 acceptance — illegal-char strip,
// 60-char truncation with ellipsis, empty/redacted-title fallback, custom
// template with {app}, {title}, {timestamp} placeholders, reserved Windows
// names handled. Collision-suffix is the pipeline's concern, not this class's.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace SnipSnap.Capture;

/// <summary>
/// Renders a final filename from process name, redacted title, and timestamp,
/// per the configured template. Stateless and reentrant.
/// </summary>
public sealed class FilenameDeriver
{
    public const string DefaultTemplate = "{app} — {title} — {timestamp}.png";

    /// <summary>Title hard cap before ellipsis truncation. Per Story 1.2 acceptance.</summary>
    public const int MaxTitleLength = 60;

    private static readonly char[] IllegalChars = ['<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    private readonly string _template;

    public FilenameDeriver(string template = DefaultTemplate)
    {
        _template = string.IsNullOrEmpty(template) ? DefaultTemplate : template;
    }

    /// <summary>
    /// Build the final filename. Empty / fully-redacted titles fall back to
    /// <c>"{app} — {timestamp}.png"</c> regardless of the template (Story 1.2
    /// acceptance — empty-title fallback is non-negotiable).
    /// </summary>
    public string Derive(string app, string redactedTitle, DateTimeOffset timestamp)
    {
        var appLabel = SanitizeAppLabel(app);
        var titleLabel = SanitizeTitle(redactedTitle);
        var timestampLabel = timestamp.ToLocalTime().ToString("yyyy-MM-dd HHmmss", CultureInfo.InvariantCulture);

        if (string.IsNullOrWhiteSpace(titleLabel))
        {
            return $"{appLabel} — {timestampLabel}.png";
        }

        return RenderTemplate(_template, appLabel, titleLabel, timestampLabel);
    }

    /// <summary>
    /// Strip <c>.exe</c> extension from <paramref name="app"/>; fold reserved
    /// Windows names so the filename doesn't get rejected by NTFS.
    /// </summary>
    private static string SanitizeAppLabel(string app)
    {
        if (string.IsNullOrEmpty(app))
        {
            return "snipsnap";
        }

        var bare = Path.GetFileNameWithoutExtension(app);
        if (string.IsNullOrEmpty(bare))
        {
            bare = app;
        }

        // Strip illegal characters first so a process name with bad bytes
        // doesn't produce a path NTFS will refuse.
        bare = StripIllegalChars(bare);

        if (ReservedNames.Contains(bare))
        {
            return bare + "_";
        }

        return string.IsNullOrEmpty(bare) ? "snipsnap" : bare;
    }

    /// <summary>
    /// Strip illegal-filesystem and control characters; collapse whitespace;
    /// truncate to <see cref="MaxTitleLength"/> chars with an ellipsis suffix.
    /// </summary>
    private static string SanitizeTitle(string title)
    {
        if (string.IsNullOrEmpty(title))
        {
            return string.Empty;
        }

        var stripped = StripIllegalChars(title);
        if (string.IsNullOrWhiteSpace(stripped))
        {
            return string.Empty;
        }

        // Collapse whitespace to single spaces.
        var collapsed = CollapseWhitespace(stripped);
        if (collapsed.Length > MaxTitleLength)
        {
            collapsed = collapsed[..MaxTitleLength].TrimEnd() + "…";
        }

        return collapsed;
    }

    private static string StripIllegalChars(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            // Strip control chars in 0x00-0x1F EXCEPT whitespace (tab, LF, CR
            // round-trip to spaces during the whitespace-collapse pass).
            if (ch < 0x20 && !char.IsWhiteSpace(ch))
            {
                continue;
            }

            // ReSharper disable once LoopCanBeConvertedToQuery — perf
            var bad = false;
            foreach (var illegal in IllegalChars)
            {
                if (ch == illegal)
                {
                    bad = true;
                    break;
                }
            }

            if (!bad)
            {
                sb.Append(ch);
            }
        }

        return sb.ToString();
    }

    private static string CollapseWhitespace(string input)
    {
        var sb = new StringBuilder(input.Length);
        var prevWasSpace = false;
        foreach (var ch in input)
        {
            if (char.IsWhiteSpace(ch))
            {
                if (!prevWasSpace)
                {
                    sb.Append(' ');
                    prevWasSpace = true;
                }
            }
            else
            {
                sb.Append(ch);
                prevWasSpace = false;
            }
        }

        return sb.ToString().Trim();
    }

    /// <summary>
    /// Substitute <c>{app}</c>, <c>{title}</c>, <c>{timestamp}</c> placeholders
    /// in <paramref name="template"/>. Anything else is literal.
    /// </summary>
    internal static string RenderTemplate(string template, string app, string title, string timestamp)
    {
        // String.Replace iterations are intentional — the placeholder set is
        // closed (3 tokens) and tiny templates make a state-machine overkill.
        return template
            .Replace("{app}", app, StringComparison.Ordinal)
            .Replace("{title}", title, StringComparison.Ordinal)
            .Replace("{timestamp}", timestamp, StringComparison.Ordinal);
    }
}
