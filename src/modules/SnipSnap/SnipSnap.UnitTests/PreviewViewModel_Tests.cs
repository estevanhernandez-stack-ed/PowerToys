// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Item 6 — PreviewViewModel: Snapshot from a pre-populated PreviewRingBuffer
// shows up in Entries; OverRedactedCommand fires telemetry.
using System.Collections.Generic;
using SnipSnap.Redaction;
using SnipSnap.UI.Telemetry;
using SnipSnap.UI.ViewModels;
using Xunit;

namespace SnipSnap.UnitTests;

public class PreviewViewModel_Tests
{
    private static RedactionPipeline BuildPipeline()
    {
        return new RedactionPipeline(Bundle.Strict, new List<AppOverride>());
    }

    [Fact]
    public void Snapshot_FromPrePopulatedRing_ShowsInEntries()
    {
        using var ring = new PreviewRingBuffer();
        ring.Add("first original", new RedactionResult("first redacted", true, new[] { "rule1" }));
        ring.Add("second original", new RedactionResult("second redacted", true, new[] { "rule2" }));

        var pipeline = BuildPipeline();
        var telemetry = new StubTelemetryEmitter();
        var vm = new PreviewViewModel(ring, pipeline, telemetry);

        Assert.Equal(2, vm.Entries.Count);
        // Newest-first ordering: "second" added last, should be at index 0.
        Assert.Equal("second original", vm.Entries[0].Original);
        Assert.Equal("first original", vm.Entries[1].Original);
    }

    [Fact]
    public void OverRedactedCommand_FiresTelemetry()
    {
        using var ring = new PreviewRingBuffer();
        ring.Add("title", new RedactionResult("redacted", true, new[] { "rule1" }));

        var pipeline = BuildPipeline();
        var telemetry = new StubTelemetryEmitter();
        var vm = new PreviewViewModel(ring, pipeline, telemetry);

        vm.Entries[0].OverRedactedCommand.Execute(null);
        Assert.Single(telemetry.Entries);
        Assert.Contains("OverRedacted", telemetry.Entries[0]);
    }

    [Fact]
    public void ShouldHaveBeenRedactedCommand_FiresTelemetry()
    {
        using var ring = new PreviewRingBuffer();
        ring.Add("title", new RedactionResult("redacted", false, System.Array.Empty<string>()));

        var pipeline = BuildPipeline();
        var telemetry = new StubTelemetryEmitter();
        var vm = new PreviewViewModel(ring, pipeline, telemetry);

        vm.Entries[0].ShouldHaveBeenRedactedCommand.Execute(null);
        Assert.Single(telemetry.Entries);
        Assert.Contains("ShouldHaveBeenRedacted", telemetry.Entries[0]);
    }

    [Fact]
    public void TestRedactionCommand_RedactsCurrentInput_UpdatesOutput()
    {
        using var ring = new PreviewRingBuffer();
        var pipeline = BuildPipeline();
        var telemetry = new StubTelemetryEmitter();
        var vm = new PreviewViewModel(ring, pipeline, telemetry);

        vm.TestInput = "Inbox - foo@bar.com";
        vm.TestRedactionCommand.Execute(null);

        // Strict bundle redacts EMAIL_ADDRESS — the redacted title shouldn't
        // contain the email.
        Assert.DoesNotContain("foo@bar.com", vm.TestOutput);
        Assert.NotEmpty(vm.TestRulesFired);
    }

    [Fact]
    public void Refresh_RereadsRingBuffer()
    {
        using var ring = new PreviewRingBuffer();
        ring.Add("first", new RedactionResult("first-r", true, System.Array.Empty<string>()));

        var pipeline = BuildPipeline();
        var telemetry = new StubTelemetryEmitter();
        var vm = new PreviewViewModel(ring, pipeline, telemetry);
        Assert.Single(vm.Entries);

        ring.Add("second", new RedactionResult("second-r", true, System.Array.Empty<string>()));
        vm.RefreshCommand.Execute(null);
        Assert.Equal(2, vm.Entries.Count);
    }
}
