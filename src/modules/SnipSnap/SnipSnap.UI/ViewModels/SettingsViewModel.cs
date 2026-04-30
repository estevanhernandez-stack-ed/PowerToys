// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-3.2. Bound to Views\SettingsPage.xaml.
// Surfaces enable/disable, bundle picker, filename template, and the
// degraded-mode status row so the user can tell whether the keyboard hook
// is actually active (vs FileSystemWatcher-only).
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using SnipSnap.Redaction;
using SnipSnap.UI.Settings;

namespace SnipSnap.UI.ViewModels;

/// <summary>
/// ViewModel for the Settings (general) page.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly IUserSettings _settings;
    private bool _isKeyboardHookActive;

    public SettingsViewModel(IUserSettings settings, bool isKeyboardHookActive = true)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _isKeyboardHookActive = isKeyboardHookActive;

        SaveCommand = new RelayCommand(Save);
        ResetCommand = new RelayCommand(Reset);

        // Bubble settings property changes onto the VM's surface so XAML
        // bindings refresh.
        _settings.PropertyChanged += OnSettingsPropertyChanged;
    }

    /// <summary>Available bundle choices for the picker.</summary>
    public static IReadOnlyList<BundleId> AvailableBundles { get; } =
        Enum.GetValues<BundleId>();

    /// <summary>Available override-kind choices for the per-app overrides page.</summary>
    public static IReadOnlyList<OverrideKind> AvailableOverrideKinds { get; } =
        Enum.GetValues<OverrideKind>();

    public bool Enabled
    {
        get => _settings.Enabled.Value;
        set => _settings.Enabled.Value = value;
    }

    public BundleId RedactionBundle
    {
        get => _settings.RedactionBundle.Value;
        set => _settings.RedactionBundle.Value = value;
    }

    public string FilenameTemplate
    {
        get => _settings.FilenameTemplate.Value;
        set => _settings.FilenameTemplate.Value = value;
    }

    public bool RespectSnippingToolFolder
    {
        get => _settings.RespectSnippingToolFolder.Value;
        set => _settings.RespectSnippingToolFolder.Value = value;
    }

    public bool InterceptWinShiftS
    {
        get => _settings.InterceptWinShiftS.Value;
        set => _settings.InterceptWinShiftS.Value = value;
    }

    public bool TelemetryEnabled
    {
        get => _settings.TelemetryEnabled.Value;
        set => _settings.TelemetryEnabled.Value = value;
    }

    /// <summary>True iff the C++ keyboard hook is registered and active.
    /// Bound to the settings-page status row.</summary>
    public bool IsKeyboardHookActive
    {
        get => _isKeyboardHookActive;
        set
        {
            if (Set(ref _isKeyboardHookActive, value))
            {
                Raise(nameof(KeyboardHookStatusText));
            }
        }
    }

    /// <summary>Human-readable status string for the settings-page row.</summary>
    public string KeyboardHookStatusText => _isKeyboardHookActive
        ? "Keyboard hook: registered"
        : "Keyboard hook: degraded mode (FileSystemWatcher only)";

    public RelayCommand SaveCommand { get; }

    public RelayCommand ResetCommand { get; }

    private void Save()
    {
        try
        {
            _settings.Save();
        }
        catch
        {
            // The settings page surfaces a degraded-mode banner separately
            // (the host emits a telemetry event on failed save). The VM
            // never throws to the binding pipeline.
        }
    }

    private void Reset()
    {
        if (_settings is UserSettings concrete)
        {
            concrete.ApplyDefaults();
        }
    }

    private void OnSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Bubble every relevant setting change up so XAML bindings refresh.
        // Filtering on the inner property name keeps spurious notifications
        // from triggering layout invalidation.
        switch (e.PropertyName)
        {
            case nameof(IUserSettings.Enabled):
                Raise(nameof(Enabled));
                break;
            case nameof(IUserSettings.RedactionBundle):
                Raise(nameof(RedactionBundle));
                break;
            case nameof(IUserSettings.FilenameTemplate):
                Raise(nameof(FilenameTemplate));
                break;
            case nameof(IUserSettings.RespectSnippingToolFolder):
                Raise(nameof(RespectSnippingToolFolder));
                break;
            case nameof(IUserSettings.InterceptWinShiftS):
                Raise(nameof(InterceptWinShiftS));
                break;
            case nameof(IUserSettings.TelemetryEnabled):
                Raise(nameof(TelemetryEnabled));
                break;
            default:
                break;
        }
    }
}
