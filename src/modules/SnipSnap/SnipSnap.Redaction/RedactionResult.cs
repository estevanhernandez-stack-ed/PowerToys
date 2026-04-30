// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-2.4 (Fail-closed orchestration). The result
// is a domain-internal shape; the integration layer at item 4 marshals between
// it and SnipSnap.Schema.WindowRecord.
using System.Collections.Generic;

namespace SnipSnap.Redaction;

/// <summary>
/// Result of a single <see cref="RedactionPipeline.Redact"/> call. The pipeline
/// never throws (KTD-5 fail-closed) — on any internal failure it returns a
/// degraded-but-successful result with <c>"pipeline_failure"</c> appended to
/// <see cref="RulesFired"/>.
/// </summary>
public sealed record RedactionResult(
    string Title,
    bool WasRedacted,
    IReadOnlyList<string> RulesFired);
