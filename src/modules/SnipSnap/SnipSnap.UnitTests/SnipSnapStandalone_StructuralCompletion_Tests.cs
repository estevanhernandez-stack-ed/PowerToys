// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
//
// Structural-completion verification for the SnipSnap.Standalone tray host
// (item 8). The actual tray-icon-appears + Win+Shift+S-end-to-end checks
// run on a real machine — see the [Fact(Skip = "RequiresDesktop")] tests
// at the bottom.
//
// The structural tests below run in CI without a real desktop session. They
// assert: (a) the project files exist where the .sln expects them; (b) the
// single-instance mutex name is distinct from SnipSnap.UI's; (c) the
// Package.appxmanifest does NOT request internetClient (PRD invariant 1);
// (d) the Publisher CN matches the documented Partner Center contract.
using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace SnipSnap.UnitTests;

public sealed class SnipSnapStandalone_StructuralCompletion_Tests
{
    /// <summary>
    /// Locate the SnipSnap.Standalone project directory by walking up from
    /// the test runtime directory to find the SnipSnap.sln, then resolving
    /// src\SnipSnap.Standalone\ relative to it. Mirrors the same shape the
    /// item 7 structural tests use.
    /// </summary>
    private static string FindStandaloneDir()
    {
        var dir = AppContext.BaseDirectory;
        for (int i = 0; i < 10; i++)
        {
            var slnPath = Path.Combine(dir, "SnipSnap.sln");
            if (File.Exists(slnPath))
            {
                return Path.Combine(dir, "src", "SnipSnap.Standalone");
            }

            var parent = Directory.GetParent(dir);
            if (parent == null)
            {
                break;
            }
            dir = parent.FullName;
        }
        throw new InvalidOperationException("Could not locate SnipSnap.sln from test runtime directory.");
    }

    [Fact]
    public void Csproj_Exists_AndReferencesSnipSnapUi()
    {
        var standaloneDir = FindStandaloneDir();
        var csproj = Path.Combine(standaloneDir, "SnipSnap.Standalone.csproj");
        Assert.True(File.Exists(csproj), $"Expected csproj at {csproj}");

        var content = File.ReadAllText(csproj);
        // Standalone is a structural peer to SnipSnap.UI per KTD-8 — it must
        // ProjectReference SnipSnap.UI so the existing MainWindow + SnipSnapHost
        // are reused without spawning a sibling exe.
        Assert.Contains("SnipSnap.UI.csproj", content);
        Assert.Contains("<UseWPF>true</UseWPF>", content);
        Assert.Contains("<UseWindowsForms>true</UseWindowsForms>", content);
        Assert.Contains("<OutputType>WinExe</OutputType>", content);
        Assert.Contains("PerMonitorV2", content);
    }

    [Fact]
    public void MutexName_DiffersFromSnipSnapUI()
    {
        // The two paths are intentionally different so the standalone tray
        // can host the UI without colliding with the PowerToys-runner-spawned
        // UI exe (predecessor item 7's contract).
        Assert.NotEqual(
            SnipSnap.UI.App.SingleInstanceMutexName,
            SnipSnap.Standalone.App.SingleInstanceMutexName);

        Assert.Equal("Global\\SnipSnapUI", SnipSnap.UI.App.SingleInstanceMutexName);
        Assert.Equal("Global\\SnipSnapStandalone", SnipSnap.Standalone.App.SingleInstanceMutexName);
    }

    [Fact]
    public void PackageAppxManifest_Exists_AndIsValidXml()
    {
        var standaloneDir = FindStandaloneDir();
        var appxManifest = Path.Combine(standaloneDir, "Package.appxmanifest");
        Assert.True(File.Exists(appxManifest), $"Expected Package.appxmanifest at {appxManifest}");

        // Must parse as XML — fail loudly if a typo broke the manifest.
        var doc = XDocument.Load(appxManifest);
        Assert.NotNull(doc.Root);
        Assert.Equal("Package", doc.Root!.Name.LocalName);
    }

    [Fact]
    public void PackageAppxManifest_Capabilities_NoInternetClient()
    {
        // PRD invariant 1: on-device only. The standalone path MUST NOT
        // request internetClient. Story 6.2 acceptance.
        var standaloneDir = FindStandaloneDir();
        var appxManifest = Path.Combine(standaloneDir, "Package.appxmanifest");
        var doc = XDocument.Load(appxManifest);

        // Walk every <Capability ...> and <rescap:Capability ...> element.
        var allCapabilities = doc.Descendants()
            .Where(e => e.Name.LocalName == "Capability")
            .Select(e => (string?)e.Attribute("Name"))
            .Where(n => !string.IsNullOrEmpty(n))
            .ToList();

        Assert.DoesNotContain("internetClient", allCapabilities);
        Assert.DoesNotContain("internetClientServer", allCapabilities);
        Assert.DoesNotContain("privateNetworkClientServer", allCapabilities);
    }

    [Fact]
    public void PackageAppxManifest_Capabilities_DeclaresRunFullTrust()
    {
        // The C++ low-level keyboard hook (item 5) requires runFullTrust
        // under MSIX. Verify it's declared.
        var standaloneDir = FindStandaloneDir();
        var appxManifest = Path.Combine(standaloneDir, "Package.appxmanifest");
        var doc = XDocument.Load(appxManifest);

        var allCapabilities = doc.Descendants()
            .Where(e => e.Name.LocalName == "Capability")
            .Select(e => (string?)e.Attribute("Name"))
            .Where(n => !string.IsNullOrEmpty(n))
            .ToList();

        Assert.Contains("runFullTrust", allCapabilities);
    }

    [Fact]
    public void PackageAppxManifest_Identity_MatchesContract()
    {
        // Identity must match the Right Click PNG precedent / Partner Center
        // CN contract documented in the checklist.
        var standaloneDir = FindStandaloneDir();
        var appxManifest = Path.Combine(standaloneDir, "Package.appxmanifest");
        var doc = XDocument.Load(appxManifest);

        var identity = doc.Descendants()
            .First(e => e.Name.LocalName == "Identity");

        Assert.Equal("EstevanHernandez.SnipSnap", (string?)identity.Attribute("Name"));
        Assert.Equal("0.1.0.0", (string?)identity.Attribute("Version"));

        var publisher = (string?)identity.Attribute("Publisher") ?? string.Empty;
        Assert.Contains("CN=Estevan Hernandez", publisher);
        Assert.Contains("O=Estevan Hernandez", publisher);
        Assert.Contains("L=Fort Worth", publisher);
        Assert.Contains("S=Texas", publisher);
        Assert.Contains("C=US", publisher);
    }

    [Fact]
    public void PackageAppxManifest_Application_PointsAtStandaloneExe()
    {
        var standaloneDir = FindStandaloneDir();
        var appxManifest = Path.Combine(standaloneDir, "Package.appxmanifest");
        var doc = XDocument.Load(appxManifest);

        var app = doc.Descendants()
            .First(e => e.Name.LocalName == "Application");

        Assert.Equal("SnipSnap.Standalone.exe", (string?)app.Attribute("Executable"));
        Assert.Equal("Windows.FullTrustApplication", (string?)app.Attribute("EntryPoint"));
    }

    [Fact]
    public void Assets_PlaceholderPngs_Exist()
    {
        var standaloneDir = FindStandaloneDir();
        var assetsDir = Path.Combine(standaloneDir, "Assets");

        Assert.True(File.Exists(Path.Combine(assetsDir, "StoreLogo.png")));
        Assert.True(File.Exists(Path.Combine(assetsDir, "Square150x150Logo.png")));
        Assert.True(File.Exists(Path.Combine(assetsDir, "Square44x44Logo.png")));
    }

    [Fact]
    public void AutostartRegistration_Constants_AreCorrect()
    {
        // The HKCU\...\Run path is fixed Windows convention — verify we
        // didn't typo it.
        Assert.Equal(
            @"Software\Microsoft\Windows\CurrentVersion\Run",
            SnipSnap.Standalone.AutostartRegistration.RunKeyPath);
        Assert.Equal("SnipSnap.Standalone", SnipSnap.Standalone.AutostartRegistration.ValueName);
    }

    [Fact]
    public void PowerToysSnipSnapDetector_Probe_DoesNotThrow_OnCleanMachine()
    {
        // On the dev box the user typically does NOT have the PowerToys
        // SnipSnap module installed. Verify the probe returns false (or
        // true if you happen to have it) without throwing.
        var result = SnipSnap.Standalone.PowerToysSnipSnapDetector.IsPowerToysSnipSnapInstalledAndEnabled();
        Assert.True(result || !result); // Tautology that asserts no-throw.
    }

    [Fact]
    public void Csproj_NotMarkedPackable()
    {
        // The standalone exe is shipped as MSIX, not NuGet. Verify
        // IsPackable=false matches the SnipSnap.UI shape.
        var standaloneDir = FindStandaloneDir();
        var csproj = Path.Combine(standaloneDir, "SnipSnap.Standalone.csproj");
        var content = File.ReadAllText(csproj);
        Assert.Contains("<IsPackable>false</IsPackable>", content);
    }

    [Fact]
    public void AppManifest_AndCsproj_DeclarePerMonitorV2()
    {
        // WinForms+WPF projects can't declare DPI awareness in both the
        // manifest AND the csproj (WFO0003 flags duplicates). The csproj
        // <ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>
        // property is the load-bearing declaration; the manifest stays
        // free of DPI tags. Verify both invariants.
        var standaloneDir = FindStandaloneDir();
        var appManifest = Path.Combine(standaloneDir, "app.manifest");
        Assert.True(File.Exists(appManifest), $"Expected app.manifest at {appManifest}");
        var manifestContent = File.ReadAllText(appManifest);
        Assert.DoesNotContain("dpiAware", manifestContent);
        Assert.DoesNotContain("dpiAwareness", manifestContent);

        var csproj = Path.Combine(standaloneDir, "SnipSnap.Standalone.csproj");
        var csprojContent = File.ReadAllText(csproj);
        Assert.Contains("<ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>", csprojContent);
    }

    [Fact(Skip = "RequiresDesktop")]
    public void TrayIcon_Appears_OnRealDesktop()
    {
        // Run on a real Windows session. Launches SnipSnap.Standalone.exe,
        // confirms the tray icon appears in the system tray, opens the
        // context menu, clicks Open Settings, confirms the SnipSnap.UI
        // MainWindow renders. Owed to next-builder-action.
    }

    [Fact(Skip = "RequiresDesktop")]
    public void WinShiftS_EndToEnd_OnRealDesktop()
    {
        // Run on a real Windows session. Launches SnipSnap.Standalone.exe,
        // presses Win+Shift+S, confirms a snapshot lands in the configured
        // Screenshots folder with the expected SnipSnap-derived filename
        // and the XMP block embedded. Owed to next-builder-action.
    }
}
