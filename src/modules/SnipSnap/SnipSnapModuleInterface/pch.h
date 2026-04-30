// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Precompiled header for SnipSnapModuleInterface. Mirrors the shape of
// microsoft/PowerToys/src/modules/PowerOCR/PowerOCRModuleInterface/pch.h so
// the source tree is byte-identical between the standalone repo (where the
// project is build-skipped — see SnipSnapModuleInterface.vcxproj's
// SkipModuleInterfaceWhenStandalone target) and the PowerToys-PR path (where
// it compiles for real against <interface/powertoy_module_interface.h>).
#pragma once

#define WIN32_LEAN_AND_MEAN
#define NOMINMAX

#include <Windows.h>
#include <Unknwn.h>

#include <atomic>
#include <mutex>
#include <string>
#include <string_view>
#include <vector>
#include <memory>
#include <optional>

#include <winrt/base.h>

#include <TraceLoggingProvider.h>
