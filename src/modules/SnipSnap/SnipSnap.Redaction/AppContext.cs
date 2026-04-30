// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-2.3 (Per-app overrides) — the redaction
// pipeline consumes a minimal, decoupled context shape rather than the full
// CaptureContext from SnipSnap.Capture, keeping the libraries independent
// (KTD-8 dual-track structural-peer principle).
namespace SnipSnap.Redaction;

/// <summary>
/// Minimal per-capture context used by <see cref="RedactionPipeline"/>. The
/// capture lib (item 4) marshals its richer CaptureContext into this shape.
/// Internal — the public API is via <c>RedactionPipeline.Redact</c>.
/// </summary>
public sealed record AppContext(string ProcessName, string? WindowClass);
