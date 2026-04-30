// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per-app override coverage per spec.md SS-2.3 + redaction-policy-spec.md
// > Per-app overrides.
using SnipSnap.Redaction;
using Xunit;
using AppContext = SnipSnap.Redaction.AppContext;

namespace SnipSnap.UnitTests;

public class PerAppOverride_Tests
{
    [Fact]
    public void TrustMode_App_YieldsNoRuleFires_EvenWithEmailInTitle()
    {
        var overrides = new[]
        {
            new AppOverride("Code.exe", null, OverrideKind.TrustMode),
        };
        var pipe = new RedactionPipeline(Bundle.Strict, overrides);

        var result = pipe.Redact("foo@bar.com - VS Code", new AppContext("Code.exe", null));

        // TrustMode bypasses all Layer A rules — title passes through verbatim.
        Assert.False(result.WasRedacted);
        Assert.Equal("foo@bar.com - VS Code", result.Title);
        Assert.DoesNotContain(LayerA.EmailAddress, result.RulesFired);
        Assert.Contains(RedactionPipeline.TrustModeRule, result.RulesFired);
    }

    [Fact]
    public void HighRedaction_App_GetsWholeTitleReplaced_WithProcessName()
    {
        var overrides = new[]
        {
            new AppOverride("1Password.exe", null, OverrideKind.HighRedaction),
        };
        var pipe = new RedactionPipeline(Bundle.Strict, overrides);

        var result = pipe.Redact("anything sensitive here", new AppContext("1Password.exe", null));

        Assert.True(result.WasRedacted);
        Assert.Equal("<1Password.exe>", result.Title);
        Assert.Contains(RedactionPipeline.HighRedactionRule, result.RulesFired);
    }

    [Fact]
    public void HighRedaction_App_WithFullPath_BareNameUsedInLabel()
    {
        var overrides = new[]
        {
            new AppOverride(@"C:\Apps\Bank\BankApp.exe", null, OverrideKind.HighRedaction),
        };
        var pipe = new RedactionPipeline(Bundle.Strict, overrides);

        var ctx = new AppContext(@"C:\Apps\Bank\BankApp.exe", null);
        var result = pipe.Redact("Acct $1,234.56", ctx);

        Assert.Equal("<BankApp.exe>", result.Title);
    }

    [Fact]
    public void Override_DoesNotMatch_DifferentApp_FallsThroughToBundle()
    {
        var overrides = new[]
        {
            new AppOverride("Code.exe", null, OverrideKind.TrustMode),
        };
        var pipe = new RedactionPipeline(Bundle.Strict, overrides);

        var result = pipe.Redact("foo@bar.com", new AppContext("notepad.exe", null));
        // No matching override — the bundle filter handles it.
        Assert.True(result.WasRedacted);
        Assert.Contains(LayerA.EmailAddress, result.RulesFired);
    }

    [Fact]
    public void Override_WithWindowClass_OnlyMatches_WhenClassAlsoMatches()
    {
        var overrides = new[]
        {
            new AppOverride("explorer.exe", "TaskManagerClass", OverrideKind.TrustMode),
        };
        var pipe = new RedactionPipeline(Bundle.Strict, overrides);

        // Same process, different class — override does NOT match.
        var miss = pipe.Redact("foo@bar.com", new AppContext("explorer.exe", "CabinetWClass"));
        Assert.True(miss.WasRedacted);
        Assert.Contains(LayerA.EmailAddress, miss.RulesFired);

        // Same process AND class — override matches, TrustMode applies.
        var hit = pipe.Redact("foo@bar.com", new AppContext("explorer.exe", "TaskManagerClass"));
        Assert.False(hit.WasRedacted);
        Assert.Contains(RedactionPipeline.TrustModeRule, hit.RulesFired);
    }

    [Fact]
    public void BrowserParse_Override_TreatsAsTrustMode_InV01()
    {
        // v0.1 BrowserParse defers to TrustMode — see TODO note in
        // RedactionPipeline.ApplyOverride. This test pins the v0.1 behavior so
        // a future v0.2 implementation has a documented baseline to migrate
        // away from.
        var overrides = new[]
        {
            new AppOverride("chrome.exe", null, OverrideKind.BrowserParse),
        };
        var pipe = new RedactionPipeline(Bundle.Strict, overrides);

        var result = pipe.Redact("Inbox - foo@bar.com - Gmail", new AppContext("chrome.exe", null));
        Assert.False(result.WasRedacted);
        Assert.Equal("Inbox - foo@bar.com - Gmail", result.Title);
    }

    [Fact]
    public void Override_ProcessName_Match_IsCaseInsensitive()
    {
        var overrides = new[]
        {
            new AppOverride("Code.exe", null, OverrideKind.TrustMode),
        };
        var pipe = new RedactionPipeline(Bundle.Strict, overrides);

        var result = pipe.Redact("foo@bar.com", new AppContext("CODE.EXE", null));
        Assert.False(result.WasRedacted);
        Assert.Contains(RedactionPipeline.TrustModeRule, result.RulesFired);
    }
}
