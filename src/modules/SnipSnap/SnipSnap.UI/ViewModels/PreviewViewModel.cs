// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-2.5. Bound to Views\PreviewPage.xaml.
// Surfaces the last-10 originals/redacteds from the volatile PreviewRingBuffer
// (PRD invariant 5 — never persisted to disk). Per-row buttons fire user-
// feedback telemetry events that item 9 surfaces in the canonical
// UserFeedbackEvent stream.
using System;
using System.Collections.ObjectModel;
using SnipSnap.Redaction;
using SnipSnap.UI.Telemetry;

namespace SnipSnap.UI.ViewModels;

/// <summary>One row in the preview list — the original title, the redacted
/// title, and the rules that fired. <see cref="OverRedactedCommand"/> /
/// <see cref="ShouldHaveBeenRedactedCommand"/> emit user-feedback telemetry
/// when the user clicks the per-row buttons.</summary>
public sealed class PreviewEntryRow : ViewModelBase
{
    private readonly ITelemetryEmitter _telemetry;

    public PreviewEntryRow(PreviewEntry entry, ITelemetryEmitter telemetry)
    {
        Original = entry.Original;
        RedactedTitle = entry.Result.Title;
        RulesFired = string.Join(", ", entry.Result.RulesFired);
        CapturedAt = entry.CapturedAt;

        _telemetry = telemetry ?? throw new ArgumentNullException(nameof(telemetry));
        OverRedactedCommand = new RelayCommand(() => _telemetry.EmitUserFeedback(new UserFeedbackEvent(DateTimeOffset.UtcNow, nameof(UserFeedbackKind.OverRedacted))));
        ShouldHaveBeenRedactedCommand = new RelayCommand(() => _telemetry.EmitUserFeedback(new UserFeedbackEvent(DateTimeOffset.UtcNow, nameof(UserFeedbackKind.ShouldHaveBeenRedacted))));
    }

    public string Original { get; }

    public string RedactedTitle { get; }

    public string RulesFired { get; }

    public DateTimeOffset CapturedAt { get; }

    public RelayCommand OverRedactedCommand { get; }

    public RelayCommand ShouldHaveBeenRedactedCommand { get; }
}

/// <summary>
/// ViewModel for the preview page. Snapshots the volatile
/// <see cref="PreviewRingBuffer"/> on Refresh and on construction.
/// </summary>
public sealed class PreviewViewModel : ViewModelBase
{
    private readonly PreviewRingBuffer _ringBuffer;
    private readonly RedactionPipeline _pipeline;
    private readonly ITelemetryEmitter _telemetry;
    private string _testInput = string.Empty;
    private string _testOutput = string.Empty;
    private string _testRulesFired = string.Empty;

    public PreviewViewModel(
        PreviewRingBuffer ringBuffer,
        RedactionPipeline pipeline,
        ITelemetryEmitter telemetry)
    {
        _ringBuffer = ringBuffer ?? throw new ArgumentNullException(nameof(ringBuffer));
        _pipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));
        _telemetry = telemetry ?? throw new ArgumentNullException(nameof(telemetry));

        Entries = new ObservableCollection<PreviewEntryRow>();
        RefreshCommand = new RelayCommand(Refresh);
        TestRedactionCommand = new RelayCommand(TestRedaction);
        Refresh();
    }

    /// <summary>Bound to the ListView ItemsSource on the preview page.</summary>
    public ObservableCollection<PreviewEntryRow> Entries { get; }

    public RelayCommand RefreshCommand { get; }

    public RelayCommand TestRedactionCommand { get; }

    /// <summary>Test surface (Story 2.4) — input the user pastes to dry-run
    /// redaction under the current bundle.</summary>
    public string TestInput
    {
        get => _testInput;
        set => Set(ref _testInput, value);
    }

    /// <summary>Output of the dry-run.</summary>
    public string TestOutput
    {
        get => _testOutput;
        set => Set(ref _testOutput, value);
    }

    /// <summary>Comma-separated list of rules that fired in the dry-run.</summary>
    public string TestRulesFired
    {
        get => _testRulesFired;
        set => Set(ref _testRulesFired, value);
    }

    /// <summary>Re-snapshot the ring buffer.</summary>
    public void Refresh()
    {
        Entries.Clear();
        var snapshot = _ringBuffer.Snapshot();
        // The ring buffer returns oldest-first; reverse so the newest is at
        // the top of the page (UX expectation per Story 2.4).
        for (var i = snapshot.Count - 1; i >= 0; i--)
        {
            Entries.Add(new PreviewEntryRow(snapshot[i], _telemetry));
        }
    }

    private void TestRedaction()
    {
        var ctx = new SnipSnap.Redaction.AppContext("test.exe", null);
        var result = _pipeline.Redact(_testInput ?? string.Empty, ctx);
        TestOutput = result.Title;
        TestRulesFired = string.Join(", ", result.RulesFired);
    }
}
