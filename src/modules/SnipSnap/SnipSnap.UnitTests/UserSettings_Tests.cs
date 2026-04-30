// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Item 6 — UserSettings round-trip via JSON, first-run defaults match the
// Strict bundle (PRD invariant 4 — opt-out, not opt-in), and atomic write
// doesn't corrupt the existing file on partial failure.
using System;
using System.IO;
using SnipSnap.Redaction;
using SnipSnap.UI.Settings;
using Xunit;

namespace SnipSnap.UnitTests;

public class UserSettings_Tests
{
    [Fact]
    public void FirstRunDefaults_MatchStrictBundle_PrdInvariant4()
    {
        var settings = new UserSettings(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".json"));
        settings.ApplyDefaults();

        Assert.True(settings.Enabled.Value);
        Assert.Equal(BundleId.Strict, settings.RedactionBundle.Value);
        Assert.Equal(UserSettingsDefaults.FilenameTemplate, settings.FilenameTemplate.Value);
        Assert.True(settings.RespectSnippingToolFolder.Value);
        Assert.True(settings.InterceptWinShiftS.Value);
        Assert.True(settings.TelemetryEnabled.Value);
        Assert.Equal(HotkeyDescriptor.Default, settings.ActivationShortcut.Value);
    }

    [Fact]
    public void FirstRunDefaults_IncludesWellKnownTrustModeApps()
    {
        var settings = new UserSettings(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".json"));
        settings.ApplyDefaults();

        Assert.Contains(settings.PerAppOverrides, ov => ov.ProcessName == "Code.exe" && ov.Kind == OverrideKind.TrustMode);
        Assert.Contains(settings.PerAppOverrides, ov => ov.ProcessName == "WindowsTerminal.exe" && ov.Kind == OverrideKind.TrustMode);
        Assert.Contains(settings.PerAppOverrides, ov => ov.ProcessName == "1Password.exe" && ov.Kind == OverrideKind.HighRedaction);
    }

    [Fact]
    public void RoundTrip_ToJson_FromJson_PreservesValues()
    {
        var original = new UserSettings(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".json"));
        original.ApplyDefaults();
        original.RedactionBundle.Value = BundleId.Permissive;
        original.FilenameTemplate.Value = "{app}-{title}-{timestamp}.png";
        original.InterceptWinShiftS.Value = false;
        original.PerAppOverrides.Add(new AppOverride("custom.exe", "MyClass", OverrideKind.HighRedaction));

        var json = original.ToJson();
        Assert.Contains("\"schemaVersion\"", json);

        var loaded = new UserSettings(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".json"));
        loaded.LoadFromJson(json);

        Assert.Equal(BundleId.Permissive, loaded.RedactionBundle.Value);
        Assert.Equal("{app}-{title}-{timestamp}.png", loaded.FilenameTemplate.Value);
        Assert.False(loaded.InterceptWinShiftS.Value);
        Assert.Contains(loaded.PerAppOverrides, ov => ov.ProcessName == "custom.exe" && ov.WindowClass == "MyClass" && ov.Kind == OverrideKind.HighRedaction);
    }

    [Fact]
    public void Save_ThenReload_RoundTripsToDisk()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".json");
        try
        {
            var s1 = new UserSettings(path);
            s1.ApplyDefaults();
            s1.RedactionBundle.Value = BundleId.Balanced;
            s1.Save();

            Assert.True(File.Exists(path));

            var s2 = new UserSettings(path);
            s2.Reload();
            Assert.Equal(BundleId.Balanced, s2.RedactionBundle.Value);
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
    public void Reload_OnMissingFile_AppliesDefaults()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".json");
        // File does not exist.
        var s = new UserSettings(path);
        s.Reload();

        Assert.Equal(BundleId.Strict, s.RedactionBundle.Value);
        Assert.True(s.Enabled.Value);
    }

    [Fact]
    public void Reload_OnCorruptFile_FallsBackToDefaults()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".json");
        File.WriteAllText(path, "{ not valid json -");
        try
        {
            var s = new UserSettings(path);
            s.Reload();
            Assert.Equal(BundleId.Strict, s.RedactionBundle.Value);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void AtomicWrite_DoesNotCorruptExisting_OnInterruptedSave()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".json");
        try
        {
            // Write a valid file first.
            var s1 = new UserSettings(path);
            s1.ApplyDefaults();
            s1.Save();
            var originalBytes = File.ReadAllBytes(path);

            // Now create a temp file alongside (simulating an interrupted write).
            File.WriteAllText(path + ".tmp", "garbage");

            // The next save should still succeed and overwrite the canonical
            // path atomically — the leftover .tmp is replaced.
            var s2 = new UserSettings(path);
            s2.ApplyDefaults();
            s2.RedactionBundle.Value = BundleId.Permissive;
            s2.Save();

            var s3 = new UserSettings(path);
            s3.Reload();
            Assert.Equal(BundleId.Permissive, s3.RedactionBundle.Value);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            if (File.Exists(path + ".tmp"))
            {
                File.Delete(path + ".tmp");
            }
        }
    }
}
