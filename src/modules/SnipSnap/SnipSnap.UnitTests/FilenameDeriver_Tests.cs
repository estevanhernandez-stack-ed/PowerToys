// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-1.5 acceptance criteria.
using System;
using SnipSnap.Capture;
using Xunit;

namespace SnipSnap.UnitTests;

public class FilenameDeriver_Tests
{
    private static readonly DateTimeOffset FixedTimestamp =
        new(2026, 4, 29, 14, 23, 1, TimeSpan.FromHours(-7));

    [Fact]
    public void Derive_DefaultTemplate_RendersAppTitleTimestamp()
    {
        var d = new FilenameDeriver();
        var result = d.Derive("OUTLOOK.EXE", "Q3 forecast", FixedTimestamp);

        Assert.Contains("OUTLOOK", result);
        Assert.Contains("Q3 forecast", result);
        Assert.EndsWith(".png", result);
    }

    [Fact]
    public void Derive_EmptyTitle_FallsBackToTimestampOnly()
    {
        var d = new FilenameDeriver();
        var result = d.Derive("notepad.exe", string.Empty, FixedTimestamp);

        Assert.DoesNotContain("—  —", result); // no double-em-dash empty slot
        Assert.Contains("notepad", result);
        Assert.EndsWith(".png", result);
    }

    [Fact]
    public void Derive_TitleStrippedToOnlyIllegalChars_FallsBackToTimestampOnly()
    {
        var d = new FilenameDeriver();
        // Every char is illegal — sanitization yields empty string, which
        // triggers the timestamp-only fallback.
        var result = d.Derive("chrome.exe", "<<>>::|||???", FixedTimestamp);

        Assert.DoesNotContain("<", result);
        Assert.DoesNotContain(">", result);
        Assert.Contains("chrome", result);
    }

    [Fact]
    public void Derive_VeryLongTitle_TruncatesWithEllipsis()
    {
        var d = new FilenameDeriver();
        var longTitle = new string('a', 200);
        var result = d.Derive("Code.exe", longTitle, FixedTimestamp);

        Assert.Contains("…", result);
    }

    [Fact]
    public void Derive_ReservedWindowsName_CON_AppendsUnderscore()
    {
        var d = new FilenameDeriver();
        var result = d.Derive("CON.exe", "test", FixedTimestamp);

        Assert.Contains("CON_", result);
    }

    [Fact]
    public void Derive_ReservedWindowsName_NUL_AppendsUnderscore()
    {
        var d = new FilenameDeriver();
        var result = d.Derive("NUL.exe", "test", FixedTimestamp);

        Assert.Contains("NUL_", result);
    }

    [Fact]
    public void Derive_IllegalCharsInTitle_AreStripped()
    {
        var d = new FilenameDeriver();
        var result = d.Derive("Code.exe", "Hello <world>", FixedTimestamp);

        Assert.DoesNotContain("<", result);
        Assert.DoesNotContain(">", result);
        Assert.Contains("Hello", result);
    }

    [Fact]
    public void Derive_CustomTemplate_WithOnlyTimestamp_RendersOnlyTimestamp()
    {
        var d = new FilenameDeriver("snip-{timestamp}.png");
        var result = d.Derive("Code.exe", "title", FixedTimestamp);

        Assert.StartsWith("snip-", result);
        Assert.EndsWith(".png", result);
    }

    [Fact]
    public void Derive_CustomTemplate_PreservesUnknownPlaceholders()
    {
        var d = new FilenameDeriver("{app}-{title}-{unknown}.png");
        var result = d.Derive("Code.exe", "myTitle", FixedTimestamp);

        Assert.Contains("Code", result);
        Assert.Contains("myTitle", result);
        // Unknown placeholders are literal text per spec.
        Assert.Contains("{unknown}", result);
    }

    [Fact]
    public void Derive_TimestampUsesYearMonthDayLocalFormat()
    {
        var d = new FilenameDeriver("{timestamp}.png");
        var result = d.Derive("app", "title", FixedTimestamp);

        // We don't assert exact wall clock (depends on test machine timezone),
        // just the format shape: yyyy-MM-dd HHmmss.
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{6}\.png$", result);
    }

    [Fact]
    public void Derive_ProcessNameWithControlChars_IsSanitized()
    {
        var d = new FilenameDeriver();
        // \x01 is a control char that should be stripped.
        var result = d.Derive("ev\x01il.exe", "test", FixedTimestamp);

        Assert.DoesNotContain('\x01', result);
        Assert.Contains("evil", result);
    }

    [Fact]
    public void Derive_AllBadProcessName_FallsBackToSnipsnap()
    {
        var d = new FilenameDeriver();
        // Process name is entirely illegal characters — should still produce
        // a valid filename via the snipsnap fallback.
        var result = d.Derive("<<>>:::", "test", FixedTimestamp);

        Assert.Contains("snipsnap", result);
        Assert.EndsWith(".png", result);
    }

    [Fact]
    public void Derive_TitleWithExactly60Chars_NotTruncated()
    {
        var d = new FilenameDeriver();
        var title60 = new string('x', 60);
        var result = d.Derive("Code.exe", title60, FixedTimestamp);

        Assert.DoesNotContain("…", result);
    }

    [Fact]
    public void Derive_TitleWith61Chars_Truncated()
    {
        var d = new FilenameDeriver();
        var title61 = new string('x', 61);
        var result = d.Derive("Code.exe", title61, FixedTimestamp);

        Assert.Contains("…", result);
    }

    [Fact]
    public void Derive_WhitespaceCollapsed()
    {
        var d = new FilenameDeriver();
        var result = d.Derive("Code.exe", "Hello    world\t\tagain", FixedTimestamp);

        Assert.Contains("Hello world again", result);
    }
}
