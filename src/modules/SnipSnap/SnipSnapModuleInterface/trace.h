// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// ETW trace provider for SnipSnap, registered/unregistered in DllMain.
// Mirrors microsoft/PowerToys/src/modules/PowerOCR/PowerOCRModuleInterface/
// trace.h — uses the canonical Microsoft.PowerToys provider GUID so events
// surface in the same diagnostic stream as every other PowerToys module.
#pragma once

#include <TraceLoggingProvider.h>

TRACELOGGING_DECLARE_PROVIDER(g_hProvider);

class Trace
{
public:
    static void RegisterProvider();
    static void UnregisterProvider();

    // Module enable / disable transitions — fires on each toggle from the
    // runner's settings UI.
    static void EnableSnipSnap(bool enabled);

    // Hotkey-fired (the runner observed the configured chord). Note: the
    // SnipSnap C++ keyboard hook (item 5) fires its own synchronous capture
    // path; this event is the runner-side signal, useful for telemetry on
    // hotkey conflicts.
    static void SnipSnapInvoked();
};
