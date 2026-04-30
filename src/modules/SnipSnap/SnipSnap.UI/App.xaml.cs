// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// WPF entry point. Single-instance check via named mutex
// (per Story 6.2 — also matters when run under PowerToys host so the runner
// can swap module shells in/out without spawning duplicate windows). Wires
// the SnipSnapHost composition root (which owns the keyboard hook +
// pipeline) and surfaces the MainWindow.
using System;
using System.Threading;
using System.Windows;
using SnipSnap.UI.Settings;
using SnipSnap.UI.Telemetry;
using SnipSnap.UI.ViewModels;
using SnipSnap.UI.Views;

namespace SnipSnap.UI;

/// <summary>
/// WPF application entry. Owns the single-instance mutex and the
/// <see cref="SnipSnapHost"/>.
/// </summary>
public partial class App : Application, System.IDisposable
{
    /// <summary>Named mutex per Story 6.2. The "Global\" prefix scopes the
    /// mutex across all sessions on the box so a per-user re-launch doesn't
    /// spawn a second pipeline holding the keyboard hook.</summary>
    public const string SingleInstanceMutexName = "Global\\SnipSnapUI";

    /// <summary>Command-line flag the PowerToys runner host (item 7) uses
    /// to invoke this exe. When present, the app skips the single-instance
    /// check (the runner manages module lifecycle itself) and renders only
    /// the page content (the runner provides the chrome).</summary>
    public const string ModuleHostFlag = "--module-host";

    private Mutex? _singleInstanceMutex;
    private SnipSnapHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var moduleHostMode = false;
        foreach (var arg in e.Args)
        {
            if (string.Equals(arg, ModuleHostFlag, StringComparison.OrdinalIgnoreCase))
            {
                moduleHostMode = true;
                break;
            }
        }

        if (!moduleHostMode)
        {
            _singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out var createdNew);
            if (!createdNew)
            {
                // Another instance already owns the mutex. Hand off to it
                // — for v0.1 we just exit cleanly. Item 8 (standalone tray)
                // wires a "show settings" handoff via named pipe.
                _singleInstanceMutex.Dispose();
                _singleInstanceMutex = null;
                Shutdown(0);
                return;
            }
        }

        // Wire settings: load from disk, apply defaults if missing/corrupt.
        var settings = new UserSettings();
        settings.Reload();

        // Real on-disk telemetry emitter — JSONL to %LOCALAPPDATA%\SnipSnap\telemetry.log.
        // The enable gate is checked per-emit so toggling TelemetryEnabled in
        // settings takes effect without a restart. Wrap in a small try/catch so
        // a fully-broken emitter never blocks app launch.
        ITelemetryEmitter telemetry;
        try
        {
            telemetry = new JsonLineTelemetryEmitter(() => settings.TelemetryEnabled.Value);
        }
        catch
        {
            telemetry = new StubTelemetryEmitter();
        }

        _host = new SnipSnapHost(settings, telemetry);
        _host.Start();

        var mainWindow = new MainWindow(settings, _host, telemetry);
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Dispose();
        base.OnExit(e);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        System.GC.SuppressFinalize(this);
        _host?.Dispose();
        _host = null;
        try
        {
            _singleInstanceMutex?.ReleaseMutex();
        }
        catch
        {
            // ReleaseMutex throws if the mutex isn't owned. Not fatal at shutdown.
        }

        _singleInstanceMutex?.Dispose();
        _singleInstanceMutex = null;
    }
}
