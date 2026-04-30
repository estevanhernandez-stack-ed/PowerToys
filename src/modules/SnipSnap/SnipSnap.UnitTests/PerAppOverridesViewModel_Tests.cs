// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Item 6 — PerAppOverridesViewModel: Add appends; Remove deletes; Save persists.
using System;
using System.IO;
using System.Linq;
using SnipSnap.Redaction;
using SnipSnap.UI.Settings;
using SnipSnap.UI.ViewModels;
using Xunit;

namespace SnipSnap.UnitTests;

public class PerAppOverridesViewModel_Tests
{
    private static UserSettings NewSettings()
    {
        var s = new UserSettings(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".json"));
        s.ApplyDefaults();
        return s;
    }

    [Fact]
    public void Add_AppendsRow()
    {
        var settings = NewSettings();
        var vm = new PerAppOverridesViewModel(settings);
        var initialCount = vm.Rows.Count;

        vm.AddCommand.Execute(null);
        Assert.Equal(initialCount + 1, vm.Rows.Count);
    }

    [Fact]
    public void Remove_DeletesSelectedRow()
    {
        var settings = NewSettings();
        var vm = new PerAppOverridesViewModel(settings);
        vm.AddCommand.Execute(null);
        var added = vm.Rows[^1];
        vm.SelectedRow = added;
        var countBefore = vm.Rows.Count;

        vm.RemoveCommand.Execute(null);
        Assert.Equal(countBefore - 1, vm.Rows.Count);
        Assert.DoesNotContain(added, vm.Rows);
    }

    [Fact]
    public void Save_PersistsToUserSettings()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".json");
        try
        {
            var settings = new UserSettings(path);
            settings.ApplyDefaults();

            var vm = new PerAppOverridesViewModel(settings);
            vm.Rows.Add(new AppOverrideRow
            {
                ProcessName = "myapp.exe",
                WindowClass = "MyClass",
                Kind = OverrideKind.HighRedaction,
            });

            vm.Save();

            // Reload from disk to confirm round-trip.
            var reloaded = new UserSettings(path);
            reloaded.Reload();
            Assert.Contains(reloaded.PerAppOverrides, ov =>
                ov.ProcessName == "myapp.exe"
                && ov.WindowClass == "MyClass"
                && ov.Kind == OverrideKind.HighRedaction);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void RemoveCommand_CanExecute_RequiresSelection()
    {
        var settings = NewSettings();
        var vm = new PerAppOverridesViewModel(settings);

        vm.SelectedRow = null;
        Assert.False(vm.RemoveCommand.CanExecute(null));

        vm.SelectedRow = vm.Rows.FirstOrDefault();
        if (vm.SelectedRow is not null)
        {
            Assert.True(vm.RemoveCommand.CanExecute(null));
        }
    }

    [Fact]
    public void AppOverrideRow_ToAppOverride_RoundTrips()
    {
        var row = new AppOverrideRow
        {
            ProcessName = "  test.exe  ",
            WindowClass = "  Cls  ",
            Kind = OverrideKind.TrustMode,
        };

        var ov = row.ToAppOverride();
        Assert.Equal("test.exe", ov.ProcessName);
        Assert.Equal("Cls", ov.WindowClass);
        Assert.Equal(OverrideKind.TrustMode, ov.Kind);
    }

    [Fact]
    public void AppOverrideRow_BlankWindowClass_BecomesNull()
    {
        var row = new AppOverrideRow
        {
            ProcessName = "test.exe",
            WindowClass = "   ",
            Kind = OverrideKind.TrustMode,
        };

        var ov = row.ToAppOverride();
        Assert.Null(ov.WindowClass);
    }
}
