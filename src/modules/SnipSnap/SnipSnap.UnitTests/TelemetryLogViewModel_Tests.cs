// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Item 6 — TelemetryLogViewModel: parses canonical JSONL log lines; handles
// malformed lines gracefully (skip, don't throw).
using System;
using System.IO;
using SnipSnap.UI.Telemetry;
using SnipSnap.UI.ViewModels;
using Xunit;

namespace SnipSnap.UnitTests;

public class TelemetryLogViewModel_Tests
{
    [Fact]
    public void ParseLine_WellFormedJson_Succeeds()
    {
        var line = "{ \"timestamp\": \"2026-04-29T12:34:56Z\", \"event\": \"SnipCaptured\", \"rulesFired\": [\"EMAIL_ADDRESS\"] }";
        var entry = TelemetryLogReader.ParseLine(line);

        Assert.NotNull(entry);
        Assert.Equal("SnipCaptured", entry!.EventName);
        Assert.Equal(2026, entry.Timestamp.Year);
    }

    [Fact]
    public void ParseLine_MalformedJson_ReturnsNull()
    {
        Assert.Null(TelemetryLogReader.ParseLine("{ malformed"));
        Assert.Null(TelemetryLogReader.ParseLine(""));
        Assert.Null(TelemetryLogReader.ParseLine("   "));
        Assert.Null(TelemetryLogReader.ParseLine("[1, 2, 3]"));  // Not an object
    }

    [Fact]
    public void Read_FromMissingFile_ReturnsEmpty()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".log");
        Assert.False(File.Exists(path));

        var read = TelemetryLogReader.Read(path);
        Assert.Empty(read);
    }

    [Fact]
    public void Read_MixedWellFormedAndMalformed_SkipsMalformed()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".log");
        try
        {
            File.WriteAllText(path,
                "{ \"event\": \"Event1\" }\n"
                + "this is malformed\n"
                + "{ \"event\": \"Event2\" }\n"
                + "\n"
                + "{ broken\n");
            var read = TelemetryLogReader.Read(path);
            Assert.Equal(2, read.Count);
            Assert.Equal("Event1", read[0].EventName);
            Assert.Equal("Event2", read[1].EventName);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ViewModel_Refresh_OrdersNewestFirst()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".log");
        try
        {
            File.WriteAllText(path,
                "{ \"event\": \"First\", \"timestamp\": \"2026-01-01T00:00:00Z\" }\n"
                + "{ \"event\": \"Second\", \"timestamp\": \"2026-02-01T00:00:00Z\" }\n");
            var vm = new TelemetryLogViewModel(path);
            // Newest-first: Second came last, so it should be at index 0.
            Assert.Equal(2, vm.Entries.Count);
            Assert.Equal("Second", vm.Entries[0].EventName);
            Assert.Equal("First", vm.Entries[1].EventName);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ViewModel_Clear_TruncatesFile()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".log");
        try
        {
            File.WriteAllText(path, "{ \"event\": \"Alive\" }\n");
            var vm = new TelemetryLogViewModel(path);
            Assert.Single(vm.Entries);

            vm.ClearCommand.Execute(null);
            Assert.Empty(vm.Entries);
            Assert.Equal(string.Empty, File.ReadAllText(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ViewModel_OnMissingFile_LoadsEmptyWithoutThrowing()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".log");
        Assert.False(File.Exists(path));

        var vm = new TelemetryLogViewModel(path);
        Assert.Empty(vm.Entries);
    }
}
