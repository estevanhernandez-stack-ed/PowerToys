// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-2.4 (Fail-closed orchestration). Implements
// PRD invariant 3: every Try/Catch returns a degraded-but-successful result;
// the screenshot is never blocked. Five failure modes per
// redaction-policy-spec.md > Fail-safe behavior all degrade identically.
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace SnipSnap.Redaction;

/// <summary>
/// Applies a <see cref="Bundle"/> + per-app overrides to a raw window title.
/// Stateless aside from the constructor-injected configuration. Thread-safe.
/// Never throws (KTD-5).
/// </summary>
public sealed class RedactionPipeline
{
    /// <summary>Telemetry / metadata sentinel for any degraded result.</summary>
    public const string PipelineFailureRule = "pipeline_failure";

    /// <summary>Sentinel rule appended for HighRedaction overrides.</summary>
    public const string HighRedactionRule = "app_override:HighRedaction";

    /// <summary>Sentinel rule appended for TrustMode overrides (so callers can
    /// tell "no rules fired" from "intentionally bypassed").</summary>
    public const string TrustModeRule = "app_override:TrustMode";

    /// <summary>Sentinel rule appended when ambiguous detection (SS-1.4 etc)
    /// produces a partial result.</summary>
    public const string PipelinePartialRule = "pipeline_partial";

    private readonly Bundle _bundle;
    private readonly IReadOnlyList<AppOverride> _overrides;
    private readonly IRedactionLogger? _logger;

    public RedactionPipeline(
        Bundle bundle,
        IReadOnlyList<AppOverride> overrides,
        IRedactionLogger? logger = null)
    {
        _bundle = bundle;
        _overrides = overrides;
        _logger = logger;
    }

    /// <summary>
    /// The active bundle's identifier (Strict / Balanced / Permissive / Custom).
    /// Surfaced to the telemetry rollup so the local log records which bundle
    /// produced the result.
    /// </summary>
    public string BundleName => _bundle.Id.ToString();

    /// <summary>
    /// Apply the bundle + overrides to <paramref name="title"/>. Always returns
    /// a non-null result. On any internal exception, returns a degraded result
    /// with empty title and <see cref="PipelineFailureRule"/> in
    /// <see cref="RedactionResult.RulesFired"/>.
    /// </summary>
    public RedactionResult Redact(string title, AppContext ctx)
    {
        // Catch-all defense in depth (KTD-5). The pipeline contract says
        // "never throw" — no matter what escapes the inner try-blocks, this
        // outer try guarantees a degraded-but-successful return.
        try
        {
            return RedactCore(title, ctx);
        }
        catch (Exception ex)
        {
            _logger?.Warn("RedactionPipeline outer catch — returning fail-closed result.", ex);
            return new RedactionResult(string.Empty, true, new[] { PipelineFailureRule });
        }
    }

    private RedactionResult RedactCore(string title, AppContext ctx)
    {
        // Empty / null title — nothing to redact, nothing failed.
        if (string.IsNullOrEmpty(title))
        {
            return new RedactionResult(string.Empty, false, Array.Empty<string>());
        }

        // -- Step 1: per-app override resolution (always wins over bundle) --
        var appOverride = ResolveOverride(ctx);
        if (appOverride is not null)
        {
            return ApplyOverride(appOverride, title, ctx);
        }

        // -- Step 2: PASSWORD_MANAGER_CLASS short-circuit --------------------
        // The password-manager rule is class-driven, not regex-driven. Check
        // it BEFORE the rule pass so the title never round-trips through the
        // other regexes (the title may contain credential fragments).
        if (_bundle.ActiveRuleNames.Contains(LayerA.PasswordManagerClass)
            && LayerA.IsPasswordManagerClass(ctx.WindowClass))
        {
            return new RedactionResult(
                "<password manager>",
                true,
                new[] { LayerA.PasswordManagerClass });
        }

        // -- Step 3: rule pass through Layer A + custom rules ----------------
        var workingTitle = title;
        var rulesFired = new List<string>();
        var anyFailure = false;

        foreach (var rule in LayerA.Rules)
        {
            if (!_bundle.ActiveRuleNames.Contains(rule.Name))
            {
                continue;
            }

            // PASSWORD_MANAGER_CLASS is class-driven — already handled above
            // and never substring-matches the title.
            if (string.Equals(rule.Name, LayerA.PasswordManagerClass, StringComparison.Ordinal))
            {
                continue;
            }

            try
            {
                if (TryApplyRule(rule, ref workingTitle, out var fired))
                {
                    rulesFired.Add(rule.Name);

                    // Whole-title rules short-circuit the rest of the pass.
                    if (rule.ReplaceWholeTitle && fired)
                    {
                        return new RedactionResult(workingTitle, true, rulesFired);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.Warn($"Rule {rule.Name} threw — skipping.", ex);
                anyFailure = true;
            }
        }

        // Apply user-defined custom rules after the built-in pass. Custom
        // rules can have whole-title replacement too.
        foreach (var rule in _bundle.CustomRules)
        {
            try
            {
                if (rule.ReplaceWholeTitle && rule.Pattern.IsMatch(workingTitle))
                {
                    rulesFired.Add(rule.Name);
                    return new RedactionResult(rule.Replacement, true, rulesFired);
                }

                var before = workingTitle;
                workingTitle = rule.Pattern.Replace(workingTitle, rule.Replacement);
                if (!ReferenceEquals(before, workingTitle) && !string.Equals(before, workingTitle, StringComparison.Ordinal))
                {
                    rulesFired.Add(rule.Name);
                }
            }
            catch (Exception ex)
            {
                _logger?.Warn($"Custom rule {rule.Name} threw — skipping.", ex);
                anyFailure = true;
            }
        }

        if (anyFailure)
        {
            // Some rule blew up — surface it via the sentinel but DON'T blank
            // the title. The KTD-5 fail-closed contract is "the screenshot is
            // never blocked"; surfacing partial-redaction is honest and useful.
            // (The full-blank case lives in the outer Redact catch.)
            rulesFired.Add(PipelineFailureRule);
        }

        var redacted = rulesFired.Count > 0;
        return new RedactionResult(workingTitle, redacted, rulesFired);
    }

    private AppOverride? ResolveOverride(AppContext ctx)
    {
        if (_overrides.Count == 0)
        {
            return null;
        }

        var bareName = ExtractBareProcessName(ctx.ProcessName);

        foreach (var ov in _overrides)
        {
            var ovBare = ExtractBareProcessName(ov.ProcessName);
            if (!string.Equals(ovBare, bareName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Optional window-class disambiguator.
            if (ov.WindowClass is not null
                && !string.Equals(ov.WindowClass, ctx.WindowClass, StringComparison.Ordinal))
            {
                continue;
            }

            return ov;
        }

        return null;
    }

    private RedactionResult ApplyOverride(AppOverride ov, string title, AppContext ctx)
    {
        switch (ov.Kind)
        {
            case OverrideKind.TrustMode:
                return new RedactionResult(title, false, new[] { TrustModeRule });

            case OverrideKind.HighRedaction:
                {
                    var bare = ExtractBareProcessName(ctx.ProcessName);
                    var label = $"<{bare}>";
                    return new RedactionResult(
                        label,
                        true,
                        new[] { HighRedactionRule });
                }

            case OverrideKind.BrowserParse:
                // TODO(v0.2 / Story 6.3): proper browser title parsing —
                // resolve URL via UI Automation, store URL origin only. v0.1
                // treats BrowserParse as TrustMode so the title passes through
                // unredacted; the per-app override row in the UI documents the
                // deferral.
                return new RedactionResult(title, false, new[] { TrustModeRule });

            default:
                _logger?.Warn($"Unknown OverrideKind {ov.Kind} — falling through to fail-closed.");
                return new RedactionResult(string.Empty, true, new[] { PipelineFailureRule });
        }
    }

    private static bool TryApplyRule(RedactionRule rule, ref string title, out bool fired)
    {
        // Rule-specific dispatch for the rules that need extra logic beyond
        // a plain regex Replace — FINANCIAL_NUMBER (Luhn) and CURRENCY_AMOUNT
        // (threshold gate). Everything else is a vanilla pattern.Replace.
        switch (rule.Name)
        {
            case LayerA.FinancialNumber:
                {
                    var (newTitle, didFire) = LayerA.ApplyFinancialNumber(title);
                    title = newTitle;
                    fired = didFire;
                    return didFire;
                }

            case LayerA.CurrencyAmount:
                {
                    var (newTitle, didFire) = LayerA.ApplyCurrencyAmount(title);
                    title = newTitle;
                    fired = didFire;
                    return didFire;
                }

            default:
                {
                    var matched = rule.Pattern.IsMatch(title);
                    if (!matched)
                    {
                        fired = false;
                        return false;
                    }

                    if (rule.ReplaceWholeTitle)
                    {
                        title = rule.Replacement;
                    }
                    else
                    {
                        title = rule.Pattern.Replace(title, rule.Replacement);
                    }

                    fired = true;
                    return true;
                }
        }
    }

    /// <summary>
    /// Extract the bare process name (e.g. <c>"Code.exe"</c>) from either a
    /// bare name or a full path. Used by per-app override matching and by
    /// HighRedaction labeling.
    /// </summary>
    private static string ExtractBareProcessName(string processName)
    {
        if (string.IsNullOrEmpty(processName))
        {
            return string.Empty;
        }

        var lastSep = processName.LastIndexOfAny(['\\', '/']);
        return lastSep >= 0 ? processName[(lastSep + 1) ..] : processName;
    }
}
