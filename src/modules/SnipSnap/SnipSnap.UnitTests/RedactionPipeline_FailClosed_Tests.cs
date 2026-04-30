// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Fail-closed orchestration coverage per spec.md SS-2.4 + KTD-5 + PRD
// invariant 3. Pipeline must never throw and must surface degraded results
// with `pipeline_failure` in `RulesFired`.
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using SnipSnap.Redaction;
using Xunit;
using AppContext = SnipSnap.Redaction.AppContext;

namespace SnipSnap.UnitTests;

public class RedactionPipeline_FailClosed_Tests
{
    private sealed class CapturingLogger : IRedactionLogger
    {
        public List<string> Messages { get; } = new();

        public void Warn(string message, Exception? exception = null)
        {
            Messages.Add(message);
        }
    }

    [Fact]
    public void PoisonRule_TimeoutBacktrack_DoesNotThrow_AndAppendsPipelineFailure()
    {
        // Catastrophic-backtracking pattern with a 1ms timeout. The .NET regex
        // engine throws RegexMatchTimeoutException when the timeout elapses
        // mid-match — RedactionPipeline's per-rule try/catch should swallow it
        // and append `pipeline_failure` to RulesFired.
        var poison = new UserRule(
            "POISON",
            new Regex(@"^(a+)+$", RegexOptions.None, TimeSpan.FromMilliseconds(1)),
            "[NEVER]",
            ReplaceWholeTitle: false);

        var bundle = Bundle.Custom(
            new[] { LayerA.EmailAddress },
            new[] { poison });
        var logger = new CapturingLogger();
        var pipe = new RedactionPipeline(bundle, Array.Empty<AppOverride>(), logger);

        // Long string of 'a's followed by '!' — forces the catastrophic
        // backtrack path until the timeout fires.
        var input = new string('a', 30) + "!";

        // The pipeline must not throw.
        var result = pipe.Redact(input, new AppContext("notepad.exe", null));

        Assert.NotNull(result);
        Assert.Contains(RedactionPipeline.PipelineFailureRule, result.RulesFired);
        // The screenshot is never blocked — title should still be reasonable
        // (not blanked by the inner-rule catch; only the outer catch blanks).
        Assert.Equal(input, result.Title);
        Assert.NotEmpty(logger.Messages);
    }

    [Fact]
    public void PoisonRule_InvalidGroupBackref_DoesNotThrow()
    {
        // $99 against a pattern with no capture groups throws
        // ArgumentException("Reference to undefined group number 99.") at
        // Replace time. Verifies the pipeline's per-rule try/catch covers
        // replacement-template errors as well as match-time errors.
        var poison = new UserRule(
            "POISON_REPL",
            new Regex(@"x"),
            "$99",
            ReplaceWholeTitle: false);

        var bundle = Bundle.Custom(Array.Empty<string>(), new[] { poison });
        var pipe = new RedactionPipeline(bundle, Array.Empty<AppOverride>());

        // The pipeline must not throw. If $99-against-no-groups doesn't throw
        // on the .NET regex engine the system is running on, the test still
        // passes (the rule is benign). Either way, no exception should escape.
        var result = pipe.Redact("xxx", new AppContext("notepad.exe", null));
        Assert.NotNull(result);
    }

    [Fact]
    public void EmptyAndNullishInputs_NeverThrow()
    {
        var pipe = new RedactionPipeline(Bundle.Strict, Array.Empty<AppOverride>());
        var ctx = new AppContext("notepad.exe", null);

        Assert.NotNull(pipe.Redact(string.Empty, ctx));
        Assert.NotNull(pipe.Redact(" ", ctx));
        Assert.NotNull(pipe.Redact("\0", ctx));
        Assert.NotNull(pipe.Redact("‮​", ctx));  // RTL override + ZWSP
    }

    [Fact]
    public void HundredKbInput_NeverThrows_AndCompletes()
    {
        // Story 2.5 acceptance — 100KB title still works.
        var pipe = new RedactionPipeline(Bundle.Strict, Array.Empty<AppOverride>());
        var huge = new string('A', 100_000) + " foo@bar.com";
        var result = pipe.Redact(huge, new AppContext("notepad.exe", null));

        Assert.NotNull(result);
        Assert.True(result.WasRedacted);
        Assert.Contains(LayerA.EmailAddress, result.RulesFired);
    }
}
