// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Item 6 — SettingsViewModel: bundle picker change updates IUserSettings;
// INPC fires correctly. Pure VM tests — no WPF Window construction.
using System;
using System.ComponentModel;
using System.IO;
using SnipSnap.Redaction;
using SnipSnap.UI.Settings;
using SnipSnap.UI.ViewModels;
using Xunit;

namespace SnipSnap.UnitTests;

public class SettingsViewModel_Tests
{
    private static UserSettings NewSettings()
    {
        var s = new UserSettings(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".json"));
        s.ApplyDefaults();
        return s;
    }

    [Fact]
    public void BundlePicker_Change_UpdatesUserSettings()
    {
        var settings = NewSettings();
        var vm = new SettingsViewModel(settings);

        vm.RedactionBundle = BundleId.Permissive;

        Assert.Equal(BundleId.Permissive, settings.RedactionBundle.Value);
    }

    [Fact]
    public void RedactionBundle_PropertyChanged_FiresCorrectly()
    {
        var settings = NewSettings();
        var vm = new SettingsViewModel(settings);

        var fired = false;
        ((INotifyPropertyChanged)vm).PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsViewModel.RedactionBundle))
            {
                fired = true;
            }
        };

        vm.RedactionBundle = BundleId.Balanced;
        Assert.True(fired);
    }

    [Fact]
    public void IsKeyboardHookActive_StatusText_DegradedMode()
    {
        var settings = NewSettings();
        var vm = new SettingsViewModel(settings, isKeyboardHookActive: false);

        Assert.False(vm.IsKeyboardHookActive);
        Assert.Contains("degraded mode", vm.KeyboardHookStatusText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void IsKeyboardHookActive_StatusText_Registered()
    {
        var settings = NewSettings();
        var vm = new SettingsViewModel(settings, isKeyboardHookActive: true);

        Assert.True(vm.IsKeyboardHookActive);
        Assert.Contains("registered", vm.KeyboardHookStatusText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Reset_AppliesDefaults()
    {
        var settings = NewSettings();
        settings.RedactionBundle.Value = BundleId.Permissive;
        var vm = new SettingsViewModel(settings);

        vm.ResetCommand.Execute(null);

        Assert.Equal(BundleId.Strict, settings.RedactionBundle.Value);
    }

    [Fact]
    public void FilenameTemplate_Change_PropagatesToSettings()
    {
        var settings = NewSettings();
        var vm = new SettingsViewModel(settings);

        vm.FilenameTemplate = "{title}.png";
        Assert.Equal("{title}.png", settings.FilenameTemplate.Value);
    }
}
