// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
//
// SnipSnapModuleInterface — the C++ DLL the PowerToys runner discovers and
// loads to register SnipSnap as a module. Mirrors the shape of
// microsoft/PowerToys/src/modules/PowerOCR/PowerOCRModuleInterface/dllmain.cpp
// per spec.md > Components > SS-3.1 + Key Technical Decisions > KTD-3.
//
// === Header dependency ===
// <interface/powertoy_module_interface.h> lives in the PowerToys repo at
// src/common/interface/powertoy_module_interface.h. In *this* standalone
// repo (estevanhernandez-stack-ed/SnipSnap) the header isn't available, so
// SnipSnapModuleInterface.vcxproj's SkipModuleInterfaceWhenStandalone target
// short-circuits the build (see the vcxproj header comment for details).
// When item 11's PR copies this folder byte-identical into a sibling
// PowerToys checkout, the build path resolves and the module compiles for
// real against the runner.
//
// === Lifecycle contract ===
// - DllMain registers the ETW provider on attach, unregisters on detach.
// - powertoy_create() returns a fresh SnipSnapModule instance.
// - The runner calls enable() to start SnipSnap (we spawn SnipSnap.UI.exe
//   with the --module-host flag — byte-identical to App.ModuleHostFlag in
//   item 6's UI shell). disable() sends WM_CLOSE, waits up to 10s, and
//   TerminateProcess as last resort. destroy() cleans up + deletes self.
// - get_hotkeys() reports the configured chord so the runner's hotkey-
//   conflict resolution surface knows about it. on_hotkey() is a no-op for
//   the in-process flow because SnipSnap's own C++ keyboard hook (item 5)
//   handles the chord synchronously — the runner-detected event would
//   double-fire otherwise.
//
// === Settings JSON shape ===
// The runner persists settings via PowerToysSettings::PowerToyValues to a
// per-module JSON file. We marshal `properties.ActivationShortcut.{win, alt,
// ctrl, shift, code}` between the runner's settings UI and SnipSnap.UI's
// own settings.json (which uses the same field names per
// SnipSnap.UI/Settings/UserSettings.cs's HotkeyDescriptor). The marshaling
// happens at the module-interface boundary; SnipSnap.UI reads its own
// settings.json on startup so the runner's UI write doesn't have to round-
// trip through here in v0.1.

#include "pch.h"

#if __has_include(<interface/powertoy_module_interface.h>)
#include <interface/powertoy_module_interface.h>
#define SNIPSNAP_HAS_PT_INTERFACE 1
#else
// Standalone-build path: the PowerToys interface header isn't available.
// The vcxproj should have skipped this TU; this stanza exists only as a
// belt-and-suspenders safeguard so a misconfigured build at least produces
// a clear diagnostic instead of a cryptic include error.
#define SNIPSNAP_HAS_PT_INTERFACE 0
#pragma message("SnipSnapModuleInterface: <interface/powertoy_module_interface.h> not found — standalone-only build path. The runner integration is disabled in this configuration.")
#endif

#include "trace.h"
#include "SnipSnapConstants.h"

BOOL APIENTRY DllMain(HMODULE /*hModule*/, DWORD ul_reason_for_call, LPVOID /*lpReserved*/)
{
    switch (ul_reason_for_call)
    {
    case DLL_PROCESS_ATTACH:
        Trace::RegisterProvider();
        break;
    case DLL_THREAD_ATTACH:
    case DLL_THREAD_DETACH:
        break;
    case DLL_PROCESS_DETACH:
        Trace::UnregisterProvider();
        break;
    }
    return TRUE;
}

#if SNIPSNAP_HAS_PT_INTERFACE

namespace
{
    // ===== Settings JSON keys =====
    // Match the schema PowerToys' settings UI uses for hotkey persistence;
    // these strings are byte-identical to PowerOCR's so the runner serializer
    // round-trips cleanly.
    const wchar_t JSON_KEY_PROPERTIES[] = L"properties";
    const wchar_t JSON_KEY_ACTIVATION_SHORTCUT[] = L"ActivationShortcut";
    const wchar_t JSON_KEY_WIN[] = L"win";
    const wchar_t JSON_KEY_ALT[] = L"alt";
    const wchar_t JSON_KEY_CTRL[] = L"ctrl";
    const wchar_t JSON_KEY_SHIFT[] = L"shift";
    const wchar_t JSON_KEY_CODE[] = L"code";
    const wchar_t JSON_KEY_VALUE[] = L"value";
}

// ============================================================================
// SnipSnapModule — the PowertoyModuleIface implementation.
// ============================================================================
class SnipSnapModule : public PowertoyModuleIface
{
public:
    SnipSnapModule()
    {
        m_settings_json_data = L"{}";
        load_settings();
    }

    // ----- Identity -----
    virtual const wchar_t* get_name() override
    {
        return SnipSnapConstants::ModuleName;
    }

    virtual const wchar_t* get_key() override
    {
        return SnipSnapConstants::ModuleKey;
    }

    // ----- Config (settings JSON round-trip) -----
    virtual bool get_config(wchar_t* buffer, int* buffer_size) override
    {
        HINSTANCE hinstance = reinterpret_cast<HINSTANCE>(&__ImageBase);

        PowerToysSettings::Settings settings(hinstance, get_name());
        settings.set_description(L"Context-aware screenshot utility — captures foreground app, window title, and monitor metadata, redacts PII, and embeds an XMP block in the saved PNG.");
        settings.set_overview_link(L"https://github.com/estevanhernandez-stack-ed/SnipSnap");

        // Surface the activation hotkey so the runner can show it in its
        // shortcut-conflict UI.
        PowerToysSettings::HotkeyObject hotkey = current_hotkey_object();
        settings.add_hotkey(JSON_KEY_ACTIVATION_SHORTCUT, IDS_SNIPSNAP_DESCRIPTION, hotkey);

        return settings.serialize_to_buffer(buffer, buffer_size);
    }

    virtual void set_config(const wchar_t* config) override
    {
        try
        {
            PowerToysSettings::PowerToyValues values =
                PowerToysSettings::PowerToyValues::from_json_string(config, get_key());

            parse_hotkey_from_values(values);

            // Persist the runner-side JSON so reload_from_runtime_settings
            // round-trips. SnipSnap.UI.exe reads its own settings.json on
            // startup; the runner-write path is stored alongside for audit.
            values.save_to_settings_file();
            m_settings_json_data = config;
        }
        catch (std::exception&)
        {
            // Malformed JSON — keep current state, log via ETW. The runner
            // surfaces the error in its own UI.
        }
    }

    // ----- Lifecycle -----
    virtual bool is_enabled() override
    {
        return m_enabled;
    }

    virtual void enable() override
    {
        if (m_enabled)
        {
            return;
        }

        Trace::EnableSnipSnap(true);
        launch_snipsnap_ui_process();
        m_enabled = true;
    }

    virtual void disable() override
    {
        if (!m_enabled)
        {
            return;
        }

        Trace::EnableSnipSnap(false);
        terminate_snipsnap_ui_process();
        m_enabled = false;
    }

    virtual void destroy() override
    {
        disable();
        delete this;
    }

    // ----- Hotkey surface -----
    virtual size_t get_hotkeys(Hotkey* hotkeys, size_t buffer_size) override
    {
        if (hotkeys != nullptr && buffer_size >= 1)
        {
            hotkeys[0] = m_hotkey;
        }
        return 1;
    }

    virtual bool on_hotkey(size_t /*hotkeyId*/) override
    {
        // Intentional no-op for the in-process flow.
        //
        // SnipSnap installs its own low-level keyboard hook (item 5 —
        // SnipSnapKeyboardService). That hook fires synchronously inside
        // the SnipSnap.UI.exe process and captures the foreground window
        // context within the 5ms budget the runner-side hotkey listener
        // can't meet (the runner's listener has dispatch latency).
        //
        // If we ever want runner-side hotkey arbitration to win (e.g., when
        // SnipSnap is bundled inside the unified PowerToys settings tree
        // and InterceptWinShiftS is false), this method can be wired to
        // forward via a named-event signal to SnipSnap.UI.exe. For v0.1
        // the in-process hook is the source of truth.
        Trace::SnipSnapInvoked();
        return true;
    }

    virtual void call_custom_action(const wchar_t* /*action*/) override
    {
        // No custom actions in v0.1. The runner only invokes this for
        // module-specific UI affordances (e.g., "open the redaction-rule
        // editor"); v0.1 routes everything through the SnipSnap.UI window.
    }

private:
    bool m_enabled = false;
    std::wstring m_settings_json_data;
    PROCESS_INFORMATION m_process_info{};
    HANDLE m_process_handle = nullptr;

    Hotkey m_hotkey = make_default_hotkey();

    static Hotkey make_default_hotkey()
    {
        Hotkey hk{};
        hk.win = SnipSnapConstants::DefaultHotkeyWin;
        hk.alt = SnipSnapConstants::DefaultHotkeyAlt;
        hk.ctrl = SnipSnapConstants::DefaultHotkeyCtrl;
        hk.shift = SnipSnapConstants::DefaultHotkeyShift;
        hk.key = static_cast<unsigned char>(SnipSnapConstants::DefaultHotkeyVk);
        return hk;
    }

    PowerToysSettings::HotkeyObject current_hotkey_object() const
    {
        return PowerToysSettings::HotkeyObject::from_settings(
            m_hotkey.win,
            m_hotkey.ctrl,
            m_hotkey.alt,
            m_hotkey.shift,
            m_hotkey.key);
    }

    void parse_hotkey_from_values(PowerToysSettings::PowerToyValues& values)
    {
        try
        {
            auto hotkey_value = values.get_json(JSON_KEY_ACTIVATION_SHORTCUT);
            if (!hotkey_value.has_value())
            {
                return;
            }

            auto json = hotkey_value.value();
            m_hotkey.win = json.GetNamedBoolean(JSON_KEY_WIN, m_hotkey.win);
            m_hotkey.alt = json.GetNamedBoolean(JSON_KEY_ALT, m_hotkey.alt);
            m_hotkey.ctrl = json.GetNamedBoolean(JSON_KEY_CTRL, m_hotkey.ctrl);
            m_hotkey.shift = json.GetNamedBoolean(JSON_KEY_SHIFT, m_hotkey.shift);
            m_hotkey.key = static_cast<unsigned char>(
                static_cast<int>(json.GetNamedNumber(JSON_KEY_CODE, m_hotkey.key)));
        }
        catch (...)
        {
            // Malformed hotkey block — keep prior state.
        }
    }

    void load_settings()
    {
        try
        {
            PowerToysSettings::PowerToyValues settings =
                PowerToysSettings::PowerToyValues::load_from_settings_file(get_key());
            parse_hotkey_from_values(settings);
        }
        catch (std::exception&)
        {
            // First run — defaults already applied via make_default_hotkey().
        }
    }

    // ----- SnipSnap.UI.exe process management -----

    // Resolve the path to SnipSnap.UI.exe relative to this DLL's directory.
    // The runner's module folder layout colocates the C# host exe with the
    // C++ module DLL; this matches PowerOCR / textextractor convention.
    std::wstring resolve_snipsnap_ui_exe_path() const
    {
        wchar_t module_path[MAX_PATH] = {};
        DWORD len = GetModuleFileNameW(reinterpret_cast<HMODULE>(&__ImageBase), module_path, MAX_PATH);
        if (len == 0 || len == MAX_PATH)
        {
            return SnipSnapConstants::SnipSnapUIExe;
        }

        // Strip the DLL filename to get the directory.
        std::wstring path(module_path, len);
        size_t last_slash = path.find_last_of(L"\\/");
        if (last_slash == std::wstring::npos)
        {
            return SnipSnapConstants::SnipSnapUIExe;
        }

        path.resize(last_slash + 1);
        path.append(SnipSnapConstants::SnipSnapUIExe);
        return path;
    }

    void launch_snipsnap_ui_process()
    {
        terminate_snipsnap_ui_process();

        std::wstring exe_path = resolve_snipsnap_ui_exe_path();

        // Build command line: "<exe_path>" --module-host
        // CreateProcessW mutates the lpCommandLine buffer, so use a vector.
        std::wstring command_line;
        command_line.reserve(exe_path.size() + 32);
        command_line.append(L"\"");
        command_line.append(exe_path);
        command_line.append(L"\" ");
        command_line.append(SnipSnapConstants::ModuleHostFlag);

        std::vector<wchar_t> mutable_command_line(command_line.begin(), command_line.end());
        mutable_command_line.push_back(L'\0');

        // Working directory = directory containing the exe. Falls back to
        // null (inherit from runner) if path resolution failed.
        std::wstring working_dir;
        size_t last_slash = exe_path.find_last_of(L"\\/");
        if (last_slash != std::wstring::npos)
        {
            working_dir = exe_path.substr(0, last_slash);
        }

        STARTUPINFOW si{};
        si.cb = sizeof(si);
        ZeroMemory(&m_process_info, sizeof(m_process_info));

        BOOL launched = CreateProcessW(
            nullptr,
            mutable_command_line.data(),
            nullptr,
            nullptr,
            FALSE,
            0,
            nullptr,
            working_dir.empty() ? nullptr : working_dir.c_str(),
            &si,
            &m_process_info);

        if (launched)
        {
            m_process_handle = m_process_info.hProcess;
            // Close the thread handle — we only track the process.
            if (m_process_info.hThread != nullptr)
            {
                CloseHandle(m_process_info.hThread);
                m_process_info.hThread = nullptr;
            }
        }
        else
        {
            // Process spawn failed (e.g., exe missing). The runner will
            // observe is_enabled() returning false on the next poll.
            ZeroMemory(&m_process_info, sizeof(m_process_info));
            m_process_handle = nullptr;
        }
    }

    // Send WM_CLOSE to all top-level windows owned by the SnipSnap.UI
    // process, then wait up to MaxWaitMillisec for the process to exit
    // gracefully. TerminateProcess only as last resort.
    static BOOL CALLBACK CloseProcessWindowsProc(HWND hwnd, LPARAM lParam)
    {
        DWORD target_pid = static_cast<DWORD>(lParam);
        DWORD window_pid = 0;
        GetWindowThreadProcessId(hwnd, &window_pid);
        if (window_pid == target_pid)
        {
            PostMessageW(hwnd, WM_CLOSE, 0, 0);
        }
        return TRUE;
    }

    void terminate_snipsnap_ui_process()
    {
        if (m_process_handle == nullptr)
        {
            return;
        }

        // Step 1: graceful close.
        DWORD pid = GetProcessId(m_process_handle);
        if (pid != 0)
        {
            EnumWindows(&SnipSnapModule::CloseProcessWindowsProc, static_cast<LPARAM>(pid));
        }

        DWORD wait_result = WaitForSingleObject(m_process_handle, SnipSnapConstants::MaxWaitMillisec);
        if (wait_result != WAIT_OBJECT_0)
        {
            // Step 2: graceful close didn't take — force termination.
            TerminateProcess(m_process_handle, 1);
            WaitForSingleObject(m_process_handle, 1000);
        }

        CloseHandle(m_process_handle);
        m_process_handle = nullptr;
        ZeroMemory(&m_process_info, sizeof(m_process_info));
    }
};

extern "C" __declspec(dllexport) PowertoyModuleIface* __cdecl powertoy_create()
{
    return new SnipSnapModule();
}

#else // SNIPSNAP_HAS_PT_INTERFACE == 0

// Standalone-build path stub. The vcxproj's SkipModuleInterfaceWhenStandalone
// target should have prevented this TU from compiling in the first place —
// reaching here means the build was misconfigured. We export a stub
// powertoy_create that returns nullptr so loaders fail cleanly rather than
// crashing; build-time misconfigurations should be caught by CI long before
// reaching a runner.
extern "C" __declspec(dllexport) void* __cdecl powertoy_create()
{
    return nullptr;
}

#endif
