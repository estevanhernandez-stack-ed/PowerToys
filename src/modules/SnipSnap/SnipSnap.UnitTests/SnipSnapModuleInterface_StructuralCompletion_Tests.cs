// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
//
// Structural-completion verification for the C++ SnipSnapModuleInterface DLL
// (item 7). The actual ETW trace + PowerToys-runner integration tests run
// on a real machine with a sibling PowerToys checkout — see the
// [Fact(Skip = "RequiresPowerToysCheckout")] tests below.
//
// The structural tests below run in CI without the PowerToys checkout. They
// assert: (a) the project files exist where the .sln expects them; (b) the
// load-bearing source files reference the right entry points; (c) the
// --module-host flag literal is byte-identical between the C# UI shell
// (App.ModuleHostFlag) and the C++ constants header (SnipSnapConstants.h's
// ModuleHostFlag). That contract is what makes the runner's spawn of
// SnipSnap.UI.exe land in the module-host code path on the C# side instead
// of fighting the single-instance mutex.
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace SnipSnap.UnitTests;

public sealed class SnipSnapModuleInterface_StructuralCompletion_Tests
{
    /// <summary>
    /// Locate the SnipSnapModuleInterface project directory by walking up
    /// from the test runtime directory to find the SnipSnap.sln, then
    /// resolving src\SnipSnapModuleInterface\ relative to it. This keeps
    /// the test resilient to the bin\Debug\net9.0 layout changes.
    /// </summary>
    private static string FindModuleInterfaceDir()
    {
        var dir = AppContext.BaseDirectory;
        for (int i = 0; i < 10; i++)
        {
            var slnPath = Path.Combine(dir, "SnipSnap.sln");
            if (File.Exists(slnPath))
            {
                return Path.Combine(dir, "src", "SnipSnapModuleInterface");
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
    public void Vcxproj_Exists_AtExpectedPath()
    {
        var moduleDir = FindModuleInterfaceDir();
        var vcxproj = Path.Combine(moduleDir, "SnipSnapModuleInterface.vcxproj");
        Assert.True(File.Exists(vcxproj), $"Expected vcxproj at {vcxproj}");
    }

    [Fact]
    public void Vcxproj_Declares_ExpectedSourceAndHeaderFiles()
    {
        var moduleDir = FindModuleInterfaceDir();
        var vcxproj = Path.Combine(moduleDir, "SnipSnapModuleInterface.vcxproj");
        var content = File.ReadAllText(vcxproj);

        Assert.Contains("dllmain.cpp", content);
        Assert.Contains("trace.cpp", content);
        Assert.Contains("pch.cpp", content);
        Assert.Contains("SnipSnapConstants.h", content);
        Assert.Contains("Resources.rc", content);
    }

    [Fact]
    public void Vcxproj_Has_StandaloneSkipTarget()
    {
        // Verify the conditional skip mechanism is wired so the standalone
        // repo's build doesn't try to compile against a non-existent
        // PowerToys interface header.
        var moduleDir = FindModuleInterfaceDir();
        var vcxproj = Path.Combine(moduleDir, "SnipSnapModuleInterface.vcxproj");
        var content = File.ReadAllText(vcxproj);

        Assert.Contains("SkipModuleInterfaceBuild", content);
        Assert.Contains("PowerToysRepoRoot", content);
        Assert.Contains("powertoy_module_interface.h", content);
    }

    [Fact]
    public void DllMain_References_PowertoyModuleIface()
    {
        var moduleDir = FindModuleInterfaceDir();
        var dllmain = Path.Combine(moduleDir, "dllmain.cpp");
        Assert.True(File.Exists(dllmain), $"Expected dllmain.cpp at {dllmain}");

        var content = File.ReadAllText(dllmain);

        // Required interface surface — the runner relies on these specific
        // method names + powertoy_create export.
        Assert.Contains("PowertoyModuleIface", content);
        Assert.Contains("powertoy_create", content);
        Assert.Contains("get_name", content);
        Assert.Contains("get_key", content);
        Assert.Contains("enable", content);
        Assert.Contains("disable", content);
        Assert.Contains("is_enabled", content);
        Assert.Contains("get_config", content);
        Assert.Contains("set_config", content);
        Assert.Contains("get_hotkeys", content);
        Assert.Contains("on_hotkey", content);
        Assert.Contains("destroy", content);
        Assert.Contains("call_custom_action", content);
    }

    [Fact]
    public void DllMain_Spawns_SnipSnapUIExe_WithModuleHostFlag()
    {
        var moduleDir = FindModuleInterfaceDir();
        var dllmain = Path.Combine(moduleDir, "dllmain.cpp");
        var content = File.ReadAllText(dllmain);

        Assert.Contains("CreateProcessW", content);
        Assert.Contains("SnipSnapConstants::SnipSnapUIExe", content);
        Assert.Contains("SnipSnapConstants::ModuleHostFlag", content);
    }

    [Fact]
    public void Trace_Provider_Matches_PowerToys_GUID()
    {
        // ETW provider GUID {38e8889b-9731-53f5-e901-e8a7c1753074} is the
        // canonical Microsoft.PowerToys provider. Mirroring it lets SnipSnap
        // surface in the same diagnostic stream as every other PowerToys
        // module per KTD-3.
        var moduleDir = FindModuleInterfaceDir();
        var trace = Path.Combine(moduleDir, "trace.cpp");
        var content = File.ReadAllText(trace);

        Assert.Contains("Microsoft.PowerToys", content);
        Assert.Contains("0x38e8889b", content);
        Assert.Contains("0x9731", content);
        Assert.Contains("0x53f5", content);
    }

    [Fact]
    public void ModuleHostFlag_BetweenUIAndModuleInterface_ByteIdentical()
    {
        // The contract item 6's subagent flagged: SnipSnap.UI's
        // App.ModuleHostFlag is the literal "--module-host"; the C++
        // SnipSnapConstants.h's ModuleHostFlag must match byte-for-byte so
        // the runner-spawned exe lands in the module-host code path on the
        // C# side instead of fighting the single-instance mutex.
        const string ExpectedFlag = "--module-host";

        // Verify the C# side via the actual constant (single source of truth
        // on that side).
        Assert.Equal(ExpectedFlag, SnipSnap.UI.App.ModuleHostFlag);

        // Verify the C++ side via source-text inspection (the C++ DLL isn't
        // built in this CI path so we can't link it).
        var moduleDir = FindModuleInterfaceDir();
        var constants = Path.Combine(moduleDir, "SnipSnapConstants.h");
        var content = File.ReadAllText(constants);

        // The literal must appear in the constants header.
        Assert.Contains($"L\"{ExpectedFlag}\"", content);
    }

    [Fact]
    public void DefaultHotkey_Matches_WinShiftS()
    {
        // The default chord must be Win+Shift+S (matches the C++ keyboard
        // hook's chord-detection in item 5 + the C# UserSettings default).
        var moduleDir = FindModuleInterfaceDir();
        var constants = Path.Combine(moduleDir, "SnipSnapConstants.h");
        var content = File.ReadAllText(constants);

        Assert.Contains("DefaultHotkeyVk = 0x53", content);          // 'S'
        Assert.Contains("DefaultHotkeyWin = true", content);
        Assert.Contains("DefaultHotkeyShift = true", content);
        Assert.Contains("DefaultHotkeyAlt = false", content);
        Assert.Contains("DefaultHotkeyCtrl = false", content);
    }

    [Fact(Skip = "RequiresPowerToysCheckout")]
    public void DllMain_Loads_UnderRealPowerToysRunner()
    {
        // Run on a real machine with a sibling PowerToys checkout; verify
        // SnipSnapModuleInterface.dll loads under PowerToys.exe and the
        // module appears in the unified settings tree. This is genuinely
        // owed to next-builder-action — the harness boundary for v0.1
        // structural completion.
    }

    [Fact(Skip = "RequiresPowerToysCheckout")]
    public void EnableDisable_RoundTrip_StartsAndStopsSnipSnapUI()
    {
        // Run on a real machine. Calls enable() → asserts SnipSnap.UI.exe
        // is spawned with --module-host; calls disable() → asserts the
        // process exits within MaxWaitMillisec without TerminateProcess.
    }
}
