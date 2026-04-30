// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Bundle filter coverage per spec.md SS-2.2 + redaction-policy-spec.md
// > Default policy bundles.
using System;
using SnipSnap.Redaction;
using Xunit;
using AppContext = SnipSnap.Redaction.AppContext;

namespace SnipSnap.UnitTests;

public class BundleFilter_Tests
{
    private static AppContext Ctx() => new("slack.exe", null);

    [Fact]
    public void Permissive_DoesNotFire_EmailAddress()
    {
        var pipe = new RedactionPipeline(Bundle.Permissive, Array.Empty<AppOverride>());
        var result = pipe.Redact("foo@bar.com - Slack", Ctx());

        // Permissive does NOT include EMAIL_ADDRESS — title passes through.
        Assert.False(result.WasRedacted);
        Assert.DoesNotContain(LayerA.EmailAddress, result.RulesFired);
        Assert.Contains("foo@bar.com", result.Title);
    }

    [Fact]
    public void Strict_Fires_EmailAddress()
    {
        var pipe = new RedactionPipeline(Bundle.Strict, Array.Empty<AppOverride>());
        var result = pipe.Redact("foo@bar.com - Slack", Ctx());

        Assert.True(result.WasRedacted);
        Assert.Contains(LayerA.EmailAddress, result.RulesFired);
        Assert.DoesNotContain("foo@bar.com", result.Title);
    }

    [Fact]
    public void Balanced_FiresSameAsStrict_InV01()
    {
        // redaction-policy-spec.md: "Strict and Balanced collapse to the same
        // set in v0.1" — Layer B not yet shipped.
        var strict = new RedactionPipeline(Bundle.Strict, Array.Empty<AppOverride>());
        var balanced = new RedactionPipeline(Bundle.Balanced, Array.Empty<AppOverride>());
        var input = "foo@bar.com - Slack";

        var s = strict.Redact(input, Ctx());
        var b = balanced.Redact(input, Ctx());
        Assert.Equal(s.Title, b.Title);
        Assert.Equal(s.WasRedacted, b.WasRedacted);
    }

    [Fact]
    public void Permissive_StillFires_FinancialAndSsnAndPwManagerAndIncognito()
    {
        var pipe = new RedactionPipeline(Bundle.Permissive, Array.Empty<AppOverride>());

        Assert.True(pipe.Redact("4111-1111-1111-1111", Ctx()).WasRedacted);
        Assert.True(pipe.Redact("123-45-6789", Ctx()).WasRedacted);
        Assert.True(pipe.Redact("Site - Incognito", Ctx()).WasRedacted);

        var pwCtx = new AppContext("1Password.exe", "AgileBits.1Password.Win.MainWindow");
        Assert.True(pipe.Redact("any title", pwCtx).WasRedacted);
    }

    [Fact]
    public void CustomBundle_AppliesUserRules()
    {
        var custom = Bundle.Custom(
            new[] { LayerA.EmailAddress },
            new[]
            {
                new UserRule(
                    "PROJECT_CODE",
                    new System.Text.RegularExpressions.Regex(@"PROJECT-\d+"),
                    "[CODE]",
                    ReplaceWholeTitle: false),
            });
        var pipe = new RedactionPipeline(custom, Array.Empty<AppOverride>());

        var result = pipe.Redact("PROJECT-1234 — foo@bar.com", Ctx());
        Assert.True(result.WasRedacted);
        Assert.Contains("PROJECT_CODE", result.RulesFired);
        Assert.Contains(LayerA.EmailAddress, result.RulesFired);
        Assert.Equal("[CODE] — [REDACTED]", result.Title);
    }
}
