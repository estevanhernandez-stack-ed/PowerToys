# SnipSnap

[Public overview - Microsoft Learn](https://learn.microsoft.com/en-us/windows/powertoys/snipsnap) (placeholder — public docs land at upstream merge time)

## Quick Links

[All Issues](https://github.com/microsoft/PowerToys/issues?q=is%3Aopen%20label%3A%22Product-SnipSnap%22)<br>
[Bugs](https://github.com/microsoft/PowerToys/issues?q=is%3Aopen%20label%3AIssue-Bug%20label%3A%22Product-SnipSnap%22)<br>
[Pull Requests](https://github.com/microsoft/PowerToys/pulls?q=is%3Apr+is%3Aopen+label%3A%22Product-SnipSnap%22)

## Overview

SnipSnap is a context-aware screenshot utility that rides alongside Windows Snipping Tool. On `Win+Shift+S`, it snapshots foreground-window context (process, title, monitor geometry) before forwarding the keystroke. After Snipping Tool saves the PNG, SnipSnap renames it with a meaningful filename (e.g., `Outlook — Q3 forecast — 2026-04-29 142301.png`) and embeds structured XMP metadata so downstream tools can read the context without parsing filenames.

**Design constraint:** on-device only. Window titles never leave the machine. All redaction runs locally. Telemetry is rule counts and event names, never content.

The full PRD/spec/redaction-policy docs live in the standalone source repo at [estevanhernandez-stack-ed/SnipSnap](https://github.com/estevanhernandez-stack-ed/SnipSnap/tree/main/docs).

## Architecture

The SnipSnap module mirrors PowerAccent's four-component shape:

```
SnipSnap/
├── SnipSnap.Capture/             # C# library — foreground snapshotter + filewatcher pipeline
├── SnipSnap.Redaction/           # C# library — Layer A regex rules + bundle filter + per-app overrides
├── SnipSnap.Schema/              # C# library — frozen v1 XMP serializer + PNG iTXt writer
├── SnipSnap.UI/                  # WPF settings host (SettingsPage, PerAppOverrides, Preview, TelemetryLog)
├── SnipSnapKeyboardService/      # C++ DLL — low-level keyboard hook (mirrors PowerAccentKeyboardService)
├── SnipSnapModuleInterface/      # C++ DLL — PowertoyModuleIface (mirrors PowerOCRModuleInterface)
└── SnipSnap.UnitTests/           # xUnit tests for the three reusable libraries
```

### Module Interface (SnipSnapModuleInterface)

`SnipSnapModuleInterface/dllmain.cpp` implements `PowertoyModuleIface`:
- Module name: `SnipSnap`
- Settings JSON: `properties.ActivationShortcut.{win,alt,ctrl,shift,code}` (default `Win+Shift+S` = code 83)
- `enable()` spawns the SnipSnap.UI exe with `--module-host`
- `disable()` sends graceful shutdown via named-pipe signal
- ETW trace provider registered via `trace.cpp`

Mirrors `PowerOCRModuleInterface` 1:1.

### Capture core (SnipSnap.Capture)

Three pieces:
- `ForegroundSnapshotter` — synchronous P/Invoke calls (`GetForegroundWindow`, `GetWindowText`, `QueryFullProcessImageName`, `MonitorFromWindow`, `GetMonitorInfo`, `GetDpiForMonitor`); produces a `CaptureContext` in <5 ms (Story 1.1 acceptance).
- `ScreenshotPipeline` — subscribes to `IKeyboardHookBridge.OnHotkey`; on press, snapshots context + queues into a 30-second TTL ring; FileSystemWatcher on `%USERPROFILE%\Pictures\Screenshots\` consumes the queue when a new PNG appears.
- `FilenameDeriver` — `{app} — {short-title} — {timestamp}.png` template with illegal-char sanitization, 60-char ellipsis truncation, collision suffixes.

`CaptureContext.RawTitle` is the only field that touches PII — held in volatile memory only, ≤30 seconds, never persisted.

### Redaction pipeline (SnipSnap.Redaction)

Layer A (regex rules) only — Layer B (NER classifier) is v0.2+. Seven core rules: FINANCIAL_NUMBER (Luhn-validated 13-19 digit + IBAN + US routing/account shapes), SSN_SHAPE, EMAIL_ADDRESS, PHONE_NUMBER, CURRENCY_AMOUNT, INCOGNITO_MARKER, PASSWORD_MANAGER_CLASS.

Three preset bundles (`Strict` / `Balanced` / `Permissive`) plus user-defined `Custom` rules and per-app overrides (`TrustMode` / `HighRedaction` / `BrowserParse`).

**Fail-closed contract:** any regex error inside a rule → log + skip rule + append `pipeline_failure` to `RedactionRulesFired`. The screenshot is never blocked. Unit tests inject a poison rule to verify all five named failure modes degrade to a successful-but-context-less capture.

### Schema (SnipSnap.Schema)

Frozen v1 XMP serializer:
- `XmpSerializer.Serialize(metadata)` → RDF/XML XMP block
- `XmpSerializer.SerializeJsonProjection(metadata)` → JSON projection
- `PngWriter.WriteIxtChunks(...)` → preserves pre-existing iTXt chunks, adds `XML:com.adobe.xmp` + `SnipSnap:metadata` chunks atomically (temp file + rename)

Schema is a public contract: v1 fields are `init`-only on records; v2+ readers ignore unknown fields.

Namespace URI: `https://snipsnap.dev/xmp/1.0/` (registered via Cloudflare Registrar — see KTD-6 in spec.md).

## Hotkey Contract

`Win+Shift+S` interception via `SetWindowsHookEx(WH_KEYBOARD_LL, ...)`, mirroring `PowerAccentKeyboardService`.

The hook **does NOT consume the keystroke** — it returns `CallNextHookEx(NULL, ...)` after firing the registered callback. Snipping Tool's overlay activates normally.

The activation shortcut is configurable from PowerToys settings; the runner's hotkey-conflict resolution applies. If the hook is denied (UAC / secure-desktop session), the C# layer logs and degrades silently (no crash, no toast).

KTD-1 (`spec.md > Key Technical Decisions`) documents why we chose low-level hook over `RegisterHotKey`: `RegisterHotKey` consumes the keystroke, which would prevent Snipping Tool from seeing it.

## Telemetry Posture

All telemetry is **local-only**. Five event classes:

- `SnipCapturedEvent` — `{snipType, appBucket, bundleId, rulesFired[]}`
- `RedactionRuleHitEvent` — `{ruleName, count}`
- `PipelineFailureEvent` — `{failureMode}`
- `LatencyEvent` — `{stage, bucketMs}`
- `UserFeedbackEvent` — `{kind: OverRedacted | ShouldHaveBeenRedacted}`

**Forbidden in any event:** title content, URL content, image data, file paths. CI grep check enforces (PRD invariant 2).

Events are written to `%LOCALAPPDATA%\SnipSnap\telemetry.log` as line-delimited JSON, rotated at 10 MB. The settings page exposes a viewer + clear-log button.

Full event-by-event documentation: [docs/telemetry.md](https://github.com/estevanhernandez-stack-ed/SnipSnap/blob/main/docs/telemetry.md) in the standalone repo.

## Privacy Posture (the three doctrinal Forever cuts)

These are baked into architecture, not settings:

1. **No fork of Snipping Tool.** SnipSnap rides alongside; if disabled, Snipping Tool works exactly as it does today.
2. **No cloud redaction.** Layer A is regex-only and on-device. Layer B (NER classifier) is also on-device, deferred to v0.2.
3. **No on-disk vault of original titles.** `CaptureContext.RawTitle` exists in memory only. CI grep check verifies no `File.WriteAll` or `JsonSerializer.Serialize` over `RawTitle` / `OriginalTitle` (PRD invariant 5).

## User Experience

`Win+Shift+S` continues to work exactly as before — Snipping Tool's overlay appears, user picks region/window/fullscreen. After save, the file lands with a meaningful name and embedded metadata. Settings live in the unified PowerToys settings tree under "SnipSnap": enable/disable, redaction bundle picker, filename template editor, per-app override grid, preview ring (last 10 captures, in-memory), telemetry log viewer.

## Debugging

To debug SnipSnap via the **runner** approach:

0. Get familiar with the overall [Debugging Process](../development/debugging.md) for PowerToys.
1. **Build** the entire PowerToys solution in Visual Studio.
2. Navigate to the **SnipSnap** folder in Solution Explorer.
3. Open the file you want to debug and set **breakpoints**.
4. Right-click on the **runner** project and select "*Set as Startup Project*".
5. Press `F5`.
6. When the PowerToys Runner launches, **enable** SnipSnap from the settings tree.
7. Open Visual Studio's "*Reattach to Process*" (`Ctrl+Alt+P`).
8. Select **PowerToys.SnipSnap.exe** from the process list.
9. Press `Win+Shift+S` against a foreground window.
10. The breakpoint should hit in the C# capture pipeline.

### Alternative: standalone debug

To debug SnipSnap.UI directly without the runner:

1. Right-click on **SnipSnap.UI** project → "*Set as Startup Project*".
2. Press `F5`.

This skips the module-interface handshake but exercises the capture + redaction + schema layers end-to-end.

### Test mode

`SnipSnap.UnitTests` includes a `TestKeyboardHookBridge` that simulates hotkey callbacks. Capture-pipeline tests run in CI without needing a real keyboard hook (which CI-environment hooks deny).

Integration tests against the real hook are gated by `[Trait("Category", "RequiresDesktop")]` and run only on a developer machine via `dotnet test --filter Category=RequiresDesktop`.
