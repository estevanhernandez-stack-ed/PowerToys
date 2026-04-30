// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
//
// Implementation of the KeyboardHook runtimeclass. The hot path here is the
// LowLevelKeyboardProc callback — every microsecond spent before
// CallNextHookEx pushes other hooks (and Snipping Tool itself) further away
// from their 5ms-ish budgets. Keep this file tight.
#include "pch.h"
#include "KeyboardListener.h"
#include "SnipSnap.KeyboardService.KeyboardHook.g.cpp"

namespace winrt::SnipSnap::KeyboardService::implementation
{
    // File-scope statics. See header for rationale.
    std::atomic<HHOOK> KeyboardHook::s_hookHandle{nullptr};
    std::atomic<KeyboardHook*> KeyboardHook::s_activeInstance{nullptr};
    std::mutex KeyboardHook::s_registrationMutex;

    void KeyboardHook::Register()
    {
        std::lock_guard<std::mutex> lock(s_registrationMutex);

        // Idempotent — if this instance already owns the singleton hook, no-op.
        if (s_activeInstance.load() == this && s_hookHandle.load() != nullptr)
        {
            return;
        }

        // If a different instance owns the hook, unhook it first. Last-writer-
        // wins ownership semantics.
        HHOOK existing = s_hookHandle.exchange(nullptr);
        if (existing != nullptr)
        {
            ::UnhookWindowsHookEx(existing);
        }

        HHOOK hook = ::SetWindowsHookExW(
            WH_KEYBOARD_LL,
            &KeyboardHook::LowLevelKeyboardProc,
            ::GetModuleHandleW(nullptr),
            0);

        if (hook == nullptr)
        {
            // UAC / secure-desktop / policy denial. The C# layer will read
            // IsRegistered == false after Register() returns and degrade to
            // FileSystemWatcher-only mode (Story 1.1 edge case).
            ::OutputDebugStringW(L"[SnipSnapKeyboardService] SetWindowsHookExW returned NULL; hook denied. Pipeline will degrade.\n");
            s_activeInstance.store(nullptr);
            return;
        }

        s_hookHandle.store(hook);
        s_activeInstance.store(this);
    }

    void KeyboardHook::Unregister()
    {
        std::lock_guard<std::mutex> lock(s_registrationMutex);

        // Only the owning instance may uninstall.
        if (s_activeInstance.load() != this)
        {
            return;
        }

        HHOOK hook = s_hookHandle.exchange(nullptr);
        if (hook != nullptr)
        {
            ::UnhookWindowsHookEx(hook);
        }

        s_activeInstance.store(nullptr);

        // Reset chord state so a future Register doesn't inherit a stale
        // half-pressed Win or Shift.
        m_chord.winDown.store(false);
        m_chord.shiftDown.store(false);
    }

    winrt::event_token KeyboardHook::HotkeyFired(
        winrt::Windows::Foundation::TypedEventHandler<
            winrt::SnipSnap::KeyboardService::KeyboardHook,
            winrt::Windows::Foundation::IInspectable> const& handler)
    {
        return m_hotkeyFired.add(handler);
    }

    void KeyboardHook::HotkeyFired(winrt::event_token const& token) noexcept
    {
        m_hotkeyFired.remove(token);
    }

    void KeyboardHook::DispatchHotkey()
    {
        // Synchronous: the subscriber owns the 5ms budget (Story 1.1).
        // Wrapped in try/catch because a throwing C# subscriber must NOT
        // bubble out of the OS hook callback — that would crash the calling
        // application's thread.
        try
        {
            m_hotkeyFired(*this, nullptr);
        }
        catch (...)
        {
            ::OutputDebugStringW(L"[SnipSnapKeyboardService] HotkeyFired subscriber threw; suppressed to keep hook chain alive.\n");
        }
    }

    LRESULT CALLBACK KeyboardHook::LowLevelKeyboardProc(int nCode, WPARAM wParam, LPARAM lParam)
    {
        // Per MSDN, nCode < 0 means "do not process; pass on" — we MUST call
        // CallNextHookEx without inspecting wParam/lParam.
        if (nCode != HC_ACTION)
        {
            return ::CallNextHookEx(nullptr, nCode, wParam, lParam);
        }

        KeyboardHook* instance = s_activeInstance.load();
        if (instance == nullptr)
        {
            return ::CallNextHookEx(nullptr, nCode, wParam, lParam);
        }

        const auto* kbd = reinterpret_cast<const KBDLLHOOKSTRUCT*>(lParam);
        const DWORD vk = kbd->vkCode;
        const bool isKeyDown = (wParam == WM_KEYDOWN || wParam == WM_SYSKEYDOWN);
        const bool isKeyUp = (wParam == WM_KEYUP || wParam == WM_SYSKEYUP);

        // Track chord modifier state. Track BOTH the Win modifier (LWIN/RWIN)
        // and the Shift modifier (LSHIFT/RSHIFT) so the chord fires on either
        // hand's keys.
        if (vk == VK_LWIN || vk == VK_RWIN)
        {
            if (isKeyDown) { instance->m_chord.winDown.store(true); }
            else if (isKeyUp) { instance->m_chord.winDown.store(false); }
        }
        else if (vk == VK_LSHIFT || vk == VK_RSHIFT || vk == VK_SHIFT)
        {
            if (isKeyDown) { instance->m_chord.shiftDown.store(true); }
            else if (isKeyUp) { instance->m_chord.shiftDown.store(false); }
        }
        else if (vk == 'S' && isKeyDown)
        {
            // Chord match: Win down + Shift down + S down. Honor the
            // settings-driven kill switch — when false, we still walk the
            // chain (so Snipping Tool sees the keystroke), we just don't
            // raise our event.
            const bool winDown = instance->m_chord.winDown.load();
            const bool shiftDown = instance->m_chord.shiftDown.load();
            const bool intercept = instance->m_interceptWinShiftS.load();

            if (winDown && shiftDown && intercept)
            {
                instance->DispatchHotkey();
            }
        }

        // CRITICAL: never consume the keystroke. Always forward to the next
        // hook. Snipping Tool's overlay is downstream of us and must see
        // Win+Shift+S to activate (KTD-1, KTD-4).
        return ::CallNextHookEx(nullptr, nCode, wParam, lParam);
    }
}
