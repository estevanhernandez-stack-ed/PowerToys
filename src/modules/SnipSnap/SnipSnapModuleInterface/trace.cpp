// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// ETW provider definition. The provider GUID
// {38e8889b-9731-53f5-e901-e8a7c1753074} is the canonical
// Microsoft.PowerToys provider — copied byte-identical from
// PowerOCRModuleInterface/trace.cpp so SnipSnap surfaces in the same
// diagnostic stream as every other PowerToys module per KTD-3.
#include "pch.h"
#include "trace.h"

TRACELOGGING_DEFINE_PROVIDER(
    g_hProvider,
    "Microsoft.PowerToys",
    // {38e8889b-9731-53f5-e901-e8a7c1753074}
    (0x38e8889b, 0x9731, 0x53f5, 0xe9, 0x01, 0xe8, 0xa7, 0xc1, 0x75, 0x30, 0x74),
    TraceLoggingOptionProjectTelemetry());

void Trace::RegisterProvider()
{
    TraceLoggingRegister(g_hProvider);
}

void Trace::UnregisterProvider()
{
    TraceLoggingUnregister(g_hProvider);
}

void Trace::EnableSnipSnap(bool enabled)
{
    TraceLoggingWrite(
        g_hProvider,
        "SnipSnap_EnableSnipSnap",
        TraceLoggingKeyword(PROJECT_KEYWORD_MEASURE),
        TraceLoggingBool(enabled, "Enabled"));
}

void Trace::SnipSnapInvoked()
{
    TraceLoggingWrite(
        g_hProvider,
        "SnipSnap_InvokeSnipSnap",
        TraceLoggingKeyword(PROJECT_KEYWORD_MEASURE));
}
