// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-2.1 (Layer A pattern rules). Frozen against
// redaction-policy-spec.md > Rule taxonomy (Layer A). Each rule has a name
// surfaced in `redactionRulesFired` per metadata-schema.md.
//
// PoC reference: poc/snipsnap_poc.py lines 117-142. The C# port is functionally
// equivalent for the regex surface; FINANCIAL_NUMBER additionally validates Luhn
// to avoid false-positives on order numbers and version strings.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace SnipSnap.Redaction;

/// <summary>
/// Layer A pattern-rule set per spec.md SS-2.1. Stateless static surface — rules
/// are precompiled (<see cref="GeneratedRegexAttribute"/> source-gen) and immutable.
/// Configurable knobs live behind <see cref="Configure"/>; the seven rule names
/// are part of the public contract because telemetry surfaces them in
/// <c>redactionRulesFired</c> arrays.
/// </summary>
public static partial class LayerA
{
    // -- Rule names (also act as the canonical strings written to the
    //    `redactionRulesFired` array per metadata-schema.md) -----------------
    public const string FinancialNumber = "FINANCIAL_NUMBER";
    public const string SsnShape = "SSN_SHAPE";
    public const string EmailAddress = "EMAIL_ADDRESS";
    public const string PhoneNumber = "PHONE_NUMBER";
    public const string CurrencyAmount = "CURRENCY_AMOUNT";
    public const string IncognitoMarker = "INCOGNITO_MARKER";
    public const string PasswordManagerClass = "PASSWORD_MANAGER_CLASS";

    // -- Configurable knobs (v0.1: only currency threshold) ------------------
    private static decimal s_currencyMinThreshold;

    /// <summary>
    /// v0.1 ships a window-class allowlist as a static set. Real class names
    /// should be verified against actual installations at v0.1 ship — these
    /// are illustrative defaults sourced from public-installer inspections.
    /// </summary>
    private static readonly ImmutableHashSet<string> KnownPasswordManagerClasses =
        ImmutableHashSet.Create<string>(
            StringComparer.Ordinal,
            "AgileBits.1Password.Win.MainWindow",
            "Bitwarden.Window.Main",
            "Bitwarden.UI.MainWindow",
            "KeePass.UI.MainForm",
            "LastPass.MainWindow");

    // -- Source-generated regexes ------------------------------------------------
    // Digit-shape gate for FINANCIAL_NUMBER. Contiguous 13-19 digit run; Luhn
    // applied separately so we can keep the regex simple.
    [GeneratedRegex(@"\b\d{13,19}\b", RegexOptions.CultureInvariant)]
    private static partial Regex FinancialDigitsRegex();

    // Hyphen / space-grouped 13-19 digit shape — covers "4111-1111-1111-1111"
    // and "4111 1111 1111 1111" Visa-style printings. The total digit count
    // (after stripping separators) lands in the same 13-19 range; Luhn is
    // applied to the digits-only form.
    [GeneratedRegex(
        @"\b\d{4}([\s\-])\d{4}\1\d{4}\1\d{1,7}\b",
        RegexOptions.CultureInvariant)]
    private static partial Regex FinancialGroupedRegex();

    // IBAN shape — two letters, two check digits, up to 30 alphanumeric.
    [GeneratedRegex(@"\b[A-Z]{2}\d{2}[A-Z0-9]{1,30}\b", RegexOptions.CultureInvariant)]
    private static partial Regex IbanRegex();

    // US ABA routing number — 9 digits, ABA mod-10 weighted checksum (3-7-1).
    [GeneratedRegex(@"\b\d{9}\b", RegexOptions.CultureInvariant)]
    private static partial Regex UsRoutingRegex();

    // US account number shape — 8-12 contiguous digits.
    [GeneratedRegex(@"\b\d{8,12}\b", RegexOptions.CultureInvariant)]
    private static partial Regex UsAccountRegex();

    [GeneratedRegex(@"\b\d{3}[\s\-]\d{2}[\s\-]\d{4}\b", RegexOptions.CultureInvariant)]
    private static partial Regex SsnRegex();

    [GeneratedRegex(
        @"\b[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}\b",
        RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    // E.164 + common US national formats. Lifted from PoC line 124.
    [GeneratedRegex(
        @"(?:\+?1[-.\s]?)?\(?[2-9]\d{2}\)?[-.\s]?\d{3}[-.\s]?\d{4}",
        RegexOptions.CultureInvariant)]
    private static partial Regex PhoneRegex();

    // Currency: $ £ € ¥ + amount.
    [GeneratedRegex(
        @"[$£€¥]\s*[\d,]+(?:\.\d{1,2})?",
        RegexOptions.CultureInvariant)]
    private static partial Regex CurrencyRegex();

    // Incognito / private mode markers — English / French / German / Japanese
    // for v0.1. i18n gap acknowledged per Story 3.3 edge case; community
    // translations slot in during v0.2.
    [GeneratedRegex(
        @"\b(Incognito|Private|InPrivate|Privates Fenster|Privé|Privat|プライベート)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IncognitoRegex();

    // -- Composite rule wrappers (built once at static-ctor time) -----------
    private static readonly RedactionRule FinancialRule =
        new(FinancialNumber, BuildFinancialPattern(), "[REDACTED]", ReplaceWholeTitle: false);

    private static readonly RedactionRule SsnRule =
        new(SsnShape, SsnRegex(), "[REDACTED]", ReplaceWholeTitle: false);

    private static readonly RedactionRule EmailRule =
        new(EmailAddress, EmailRegex(), "[REDACTED]", ReplaceWholeTitle: false);

    private static readonly RedactionRule PhoneRule =
        new(PhoneNumber, PhoneRegex(), "[REDACTED]", ReplaceWholeTitle: false);

    private static readonly RedactionRule CurrencyRule =
        new(CurrencyAmount, CurrencyRegex(), "[REDACTED]", ReplaceWholeTitle: false);

    private static readonly RedactionRule IncognitoRule =
        new(IncognitoMarker, IncognitoRegex(), "<incognito>", ReplaceWholeTitle: true);

    // PASSWORD_MANAGER_CLASS fires by class lookup, not regex match — the
    // pattern here is a never-match sentinel so the rule pass treats it as
    // class-driven (RedactionPipeline checks IsPasswordManagerClass directly).
    private static readonly RedactionRule PasswordManagerRule =
        new(PasswordManagerClass, NeverMatchRegex(), "<password manager>", ReplaceWholeTitle: true);

    [GeneratedRegex(@"(?!)", RegexOptions.CultureInvariant)]
    private static partial Regex NeverMatchRegex();

    /// <summary>
    /// Public, immutable list of all seven Layer A rules in canonical order.
    /// Order is observable (telemetry / preview UX) so it's part of the contract.
    /// </summary>
    public static IReadOnlyList<RedactionRule> Rules { get; } = ImmutableArray.Create(
        FinancialRule,
        SsnRule,
        EmailRule,
        PhoneRule,
        CurrencyRule,
        IncognitoRule,
        PasswordManagerRule);

    /// <summary>
    /// Configure runtime knobs. v0.1 only exposes the currency threshold;
    /// future knobs slot in additively without breaking the API.
    /// </summary>
    /// <param name="currencyMinThreshold">Currency amounts strictly less than this fire
    /// no rule. Default <c>0</c> (every currency hit fires).</param>
    public static void Configure(decimal currencyMinThreshold = 0m)
    {
        s_currencyMinThreshold = currencyMinThreshold;
    }

    /// <summary>
    /// Window-class allowlist check for PASSWORD_MANAGER_CLASS. Returns true
    /// when <paramref name="windowClass"/> is a known password-manager main
    /// window class. Comparison is ordinal (window-class strings ARE case-
    /// sensitive on Win32).
    /// </summary>
    public static bool IsPasswordManagerClass(string? windowClass)
    {
        if (string.IsNullOrEmpty(windowClass))
        {
            return false;
        }

        return KnownPasswordManagerClasses.Contains(windowClass);
    }

    /// <summary>
    /// Apply the FINANCIAL_NUMBER rule with Luhn validation. Public so tests
    /// can exercise the Luhn boundary directly without going through the full
    /// pipeline.
    /// </summary>
    /// <returns>(redacted-title, did-fire).</returns>
    internal static (string Title, bool Fired) ApplyFinancialNumber(string title)
    {
        var changed = false;
        var output = title;

        // Hyphen / space-grouped 16-digit cards FIRST — the contiguous-run
        // regex below would only match the 4-digit sub-runs separately and
        // miss the Luhn check on the full number.
        output = FinancialGroupedRegex().Replace(output, m =>
        {
            var digitsOnly = StripNonDigits(m.Value);
            if (digitsOnly.Length >= 13 && digitsOnly.Length <= 19 && IsValidLuhn(digitsOnly))
            {
                changed = true;
                return "[REDACTED]";
            }

            return m.Value;
        });

        // Luhn-validated 13-19 digit sequences (credit cards).
        output = FinancialDigitsRegex().Replace(output, m =>
        {
            if (IsValidLuhn(m.Value))
            {
                changed = true;
                return "[REDACTED]";
            }

            return m.Value;
        });

        // IBAN shapes.
        output = IbanRegex().Replace(output, m =>
        {
            changed = true;
            return "[REDACTED]";
        });

        // US ABA routing — 9 digits with weighted-checksum validation. Run
        // BEFORE the looser 8-12 account shape so a 9-digit ABA doesn't get
        // double-classified.
        output = UsRoutingRegex().Replace(output, m =>
        {
            if (IsValidAbaRouting(m.Value))
            {
                changed = true;
                return "[REDACTED]";
            }

            return m.Value;
        });

        // US account number shapes — 8-12 digits, no checksum (the shape itself
        // is broad; redaction-policy-spec calls it out as a known false-
        // positive risk that the per-app TrustMode override exists to mitigate).
        output = UsAccountRegex().Replace(output, m =>
        {
            changed = true;
            return "[REDACTED]";
        });

        return (output, changed);
    }

    /// <summary>
    /// Apply the CURRENCY_AMOUNT rule with the configured threshold gate.
    /// Currency amounts strictly less than the threshold pass through.
    /// </summary>
    internal static (string Title, bool Fired) ApplyCurrencyAmount(string title)
    {
        var changed = false;

        var output = CurrencyRegex().Replace(title, m =>
        {
            // Strip the currency sign + commas + whitespace; parse the rest.
            var raw = m.Value;
            var span = raw.AsSpan();
            var digits = new System.Text.StringBuilder(raw.Length);
            foreach (var ch in span)
            {
                if (char.IsDigit(ch) || ch == '.')
                {
                    digits.Append(ch);
                }
            }

            if (!decimal.TryParse(
                    digits.ToString(),
                    System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var amount))
            {
                // Couldn't parse — be conservative, fire the rule.
                changed = true;
                return "[REDACTED]";
            }

            if (amount < s_currencyMinThreshold)
            {
                return m.Value;
            }

            changed = true;
            return "[REDACTED]";
        });

        return (output, changed);
    }

    /// <summary>
    /// Composite "financial pattern" used by the public Rules list. The actual
    /// substitution logic lives in <see cref="ApplyFinancialNumber"/> — this
    /// regex serves only as a discoverability hint for tooling (and as the
    /// pattern surfaced when a caller iterates Rules). Any caller that just
    /// runs <see cref="RedactionRule.Pattern"/>.Replace will get an over-broad
    /// non-Luhn-validated result; <see cref="RedactionPipeline"/> dispatches
    /// to the apply-* methods by rule name instead.
    /// </summary>
    private static Regex BuildFinancialPattern()
    {
        // Union of the four shapes — used only as a "would this rule fire?"
        // hint, not for substitution.
        return new Regex(
            @"(\b\d{13,19}\b|\b[A-Z]{2}\d{2}[A-Z0-9]{1,30}\b|\b\d{8,12}\b)",
            RegexOptions.CultureInvariant);
    }

    private static string StripNonDigits(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (var ch in s)
        {
            if (char.IsDigit(ch))
            {
                sb.Append(ch);
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Standard Luhn algorithm. Returns true when the digit string passes the
    /// Luhn checksum. Empty / non-numeric input returns false.
    /// </summary>
    internal static bool IsValidLuhn(string digits)
    {
        if (string.IsNullOrEmpty(digits))
        {
            return false;
        }

        var sum = 0;
        var alternate = false;
        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var ch = digits[i];
            if (!char.IsDigit(ch))
            {
                return false;
            }

            var n = ch - '0';
            if (alternate)
            {
                n *= 2;
                if (n > 9)
                {
                    n -= 9;
                }
            }

            sum += n;
            alternate = !alternate;
        }

        return sum % 10 == 0;
    }

    /// <summary>
    /// US ABA routing-number checksum. Weighted sum (3,7,1,3,7,1,3,7,1) of the
    /// nine digits must be 0 mod 10.
    /// </summary>
    internal static bool IsValidAbaRouting(string digits)
    {
        if (digits.Length != 9)
        {
            return false;
        }

        ReadOnlySpan<int> weights = [3, 7, 1, 3, 7, 1, 3, 7, 1];
        var sum = 0;
        for (var i = 0; i < 9; i++)
        {
            var ch = digits[i];
            if (!char.IsDigit(ch))
            {
                return false;
            }

            sum += (ch - '0') * weights[i];
        }

        return sum % 10 == 0;
    }
}
