// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Pre-compiled header for SnipSnapKeyboardService — mirrors PowerAccent's
// pch.h shape so the cppwinrt build pipeline behaves identically.
#pragma once

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <Windows.h>

#include <atomic>
#include <mutex>

#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.Foundation.Collections.h>
