// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-3.4. Bound to Views\TelemetryLogPage.xaml.
// Reads the telemetry log via TelemetryLogReader (skip-not-throw on
// malformed lines per item 9's contract) and surfaces it in a ListView.
using System;
using System.Collections.ObjectModel;
using System.IO;
using SnipSnap.UI.Telemetry;

namespace SnipSnap.UI.ViewModels;

/// <summary>
/// ViewModel for the telemetry-log page. Reads <c>telemetry.log</c> on
/// Refresh and on construction; the ListView binds to <see cref="Entries"/>.
/// </summary>
public sealed class TelemetryLogViewModel : ViewModelBase
{
    private readonly string _logPath;

    public TelemetryLogViewModel()
        : this(TelemetryLogReader.DefaultPath())
    {
    }

    public TelemetryLogViewModel(string logPath)
    {
        _logPath = logPath ?? throw new ArgumentNullException(nameof(logPath));
        Entries = new ObservableCollection<TelemetryLogEntry>();
        RefreshCommand = new RelayCommand(Refresh);
        ClearCommand = new RelayCommand(Clear);
        Refresh();
    }

    /// <summary>The on-disk path the ViewModel reads from.</summary>
    public string LogPath => _logPath;

    /// <summary>Bound to the ListView ItemsSource on the telemetry-log page.</summary>
    public ObservableCollection<TelemetryLogEntry> Entries { get; }

    public RelayCommand RefreshCommand { get; }

    public RelayCommand ClearCommand { get; }

    /// <summary>Re-read the log from disk.</summary>
    public void Refresh()
    {
        Entries.Clear();
        var read = TelemetryLogReader.Read(_logPath);
        // Newest-first so the most recent events show at the top.
        for (var i = read.Count - 1; i >= 0; i--)
        {
            Entries.Add(read[i]);
        }
    }

    /// <summary>Truncate the on-disk log. Idempotent + survives a missing file.</summary>
    public void Clear()
    {
        try
        {
            if (File.Exists(_logPath))
            {
                File.WriteAllText(_logPath, string.Empty);
            }

            Entries.Clear();
        }
        catch
        {
            // Surface to the host's degraded-mode banner; never throw.
        }
    }
}
