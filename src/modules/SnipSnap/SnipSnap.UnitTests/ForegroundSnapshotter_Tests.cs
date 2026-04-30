// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Most P/Invoke surfaces aren't easily mockable. We cover the null-foreground
// path and reserve the real-desktop integration to a manual verification beat.
using SnipSnap.Capture;
using SnipSnap.Schema;
using Xunit;

namespace SnipSnap.UnitTests;

public class ForegroundSnapshotter_Tests
{
    [Fact]
    public void Snapshot_DoesNotThrow_OnAnyEnvironment()
    {
        // Snapshot must never throw — KTD-5 fail-closed contract. CI runs
        // under SYSTEM with no foreground window; this is the headless case.
        var snapshotter = new ForegroundSnapshotter();
        var result = snapshotter.Snapshot();

        // Either a real foreground window was found (dev machine) or null
        // (CI / no desktop). Both are valid; what matters is no exception.
        if (result is not null)
        {
            Assert.NotNull(result.ProcessName);
            Assert.NotNull(result.MonitorGeometry);
            Assert.True(result.MonitorDpiScale > 0);
            Assert.Equal(SnipType.Unknown, result.SnipType);
        }
    }

    [Fact]
    public void Snapshot_RecordsTimingForBudgetAssertion()
    {
        var snapshotter = new ForegroundSnapshotter();
        snapshotter.Snapshot();
        // LastSnapshotMicros gets populated even on null returns. Story 1.1
        // budget is 5000 microseconds (5ms) on a real desktop; we only assert
        // the timer ran at all here. The real-desktop integration test
        // enforces the 5ms cap.
        Assert.True(snapshotter.LastSnapshotMicros >= 0);
    }

    [Fact(Skip = "RequiresDesktop — exercise on a real Windows session via the dev-machine integration suite.")]
    public void Snapshot_Under5Milliseconds_OnRealDesktop()
    {
        var snapshotter = new ForegroundSnapshotter();
        snapshotter.Snapshot();
        Assert.True(snapshotter.LastSnapshotMicros < 5000, $"Snapshot took {snapshotter.LastSnapshotMicros}us — Story 1.1 budget is 5000us.");
    }
}
