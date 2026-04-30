// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Top-level window for SnipSnap.UI. Hosts a TabControl wiring the four
// pages (General / Per-app overrides / Preview / Telemetry log). Wires
// each page's DataContext to the shared SnipSnapHost.
using System.Windows;
using SnipSnap.UI.Settings;
using SnipSnap.UI.Telemetry;
using SnipSnap.UI.ViewModels;

namespace SnipSnap.UI.Views;

/// <summary>
/// Top-level shell window. Tabs are the v0.1 navigation surface; item 7's
/// PowerToys runner host hides the chrome and surfaces the pages directly.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow(IUserSettings settings, SnipSnapHost host, ITelemetryEmitter telemetry)
    {
        InitializeComponent();

        SettingsPageHost.DataContext = new SettingsViewModel(settings, host.IsKeyboardHookActive);
        PerAppOverridesPageHost.DataContext = new PerAppOverridesViewModel(settings);
        PreviewPageHost.DataContext = new PreviewViewModel(host.PreviewRing, host.RedactionPipeline, telemetry);
        TelemetryLogPageHost.DataContext = new TelemetryLogViewModel();
    }
}
