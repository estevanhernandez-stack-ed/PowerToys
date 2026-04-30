// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Module-level constants for SnipSnapModuleInterface. Per spec.md > Components
// > SS-3.1 + spec.md > Key Technical Decisions > KTD-3 (mirror PowerOCR
// module-bar precedent). The hotkey defaults match the shape PowerToys'
// runner expects so the shortcut-conflict resolution surface sees a familiar
// structure.
#pragma once

namespace SnipSnapConstants
{
    // Identity surface — runner reads these to populate the module list.
    constexpr wchar_t ModuleKey[] = L"SnipSnap";
    constexpr wchar_t ModuleName[] = L"SnipSnap";

    // The contract from item 6: SnipSnap.UI's App.ModuleHostFlag is the
    // byte-identical literal "--module-host". When the runner spawns the UI
    // exe with this flag, App.OnStartup skips the Global\SnipSnapUI single-
    // instance mutex (the runner manages module lifecycle) and renders the
    // page content as if hosted. Keeping these strings byte-identical between
    // C++ and C# is the surface contract; a unit test in
    // SnipSnap.UnitTests/SnipSnapModuleInterface_StructuralCompletion_Tests
    // asserts the literal values match.
    constexpr wchar_t ModuleHostFlag[] = L"--module-host";
    constexpr wchar_t SnipSnapUIExe[] = L"SnipSnap.UI.exe";

    // Default activation hotkey: Win+Shift+S (vk = 0x53 = 'S'). Mirrors
    // PowerOCR's hotkey-JSON shape so the runner's hotkey-conflict resolution
    // surface sees a familiar structure.
    constexpr int DefaultHotkeyVk = 0x53; // 'S'
    constexpr bool DefaultHotkeyWin = true;
    constexpr bool DefaultHotkeyAlt = false;
    constexpr bool DefaultHotkeyCtrl = false;
    constexpr bool DefaultHotkeyShift = true;

    // Process shutdown timeout for disable() / destroy(). Matches PowerOCR's
    // 10-second wait before TerminateProcess.
    constexpr int MaxWaitMillisec = 10000;
}
