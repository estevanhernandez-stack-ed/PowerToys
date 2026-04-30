// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-3.2 + Data Model. Persists to
// %LOCALAPPDATA%\SnipSnap\settings.json. First-run defaults match Strict
// bundle (PRD invariant 4 — opt-out, not opt-in). Atomic write via temp file
// + File.Move overwrite so a crash mid-write doesn't corrupt the existing
// settings file.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using SnipSnap.Redaction;

namespace SnipSnap.UI.Settings;

/// <summary>
/// Production <see cref="IUserSettings"/> backed by
/// <c>%LOCALAPPDATA%\SnipSnap\settings.json</c>. JSON shape matches the canonical
/// example in spec.md Data Model. INPC-aware so XAML bindings refresh on
/// any change.
/// </summary>
public sealed class UserSettings : IUserSettings
{
    /// <summary>v0.1 schema version. Bumped only when a migrating change ships
    /// — see PRD invariant 6 (schema-is-contract).</summary>
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase),
        },
    };

    private readonly string _path;
    private readonly ObservableCollection<AppOverride> _perAppOverrides = new();
    private readonly ObservableCollection<UserRule> _customRules = new();

    /// <summary>
    /// Construct using the default path (<c>%LOCALAPPDATA%\SnipSnap\settings.json</c>).
    /// </summary>
    public UserSettings()
        : this(DefaultPath())
    {
    }

    /// <summary>Construct using an explicit path. Used by unit tests.</summary>
    public UserSettings(string path)
    {
        _path = path ?? throw new ArgumentNullException(nameof(path));

        Enabled = new SettingItem<bool>(true);
        RedactionBundle = new SettingItem<BundleId>(BundleId.Strict);
        FilenameTemplate = new SettingItem<string>(UserSettingsDefaults.FilenameTemplate);
        RespectSnippingToolFolder = new SettingItem<bool>(true);
        InterceptWinShiftS = new SettingItem<bool>(true);
        TelemetryEnabled = new SettingItem<bool>(true);
        ActivationShortcut = new SettingItem<HotkeyDescriptor>(HotkeyDescriptor.Default);

        // Wire each SettingItem's INPC onto our own so consumers can listen
        // to a single PropertyChanged surface and pick up any sub-change.
        Enabled.PropertyChanged += BubblePropertyChanged(nameof(Enabled));
        RedactionBundle.PropertyChanged += BubblePropertyChanged(nameof(RedactionBundle));
        FilenameTemplate.PropertyChanged += BubblePropertyChanged(nameof(FilenameTemplate));
        RespectSnippingToolFolder.PropertyChanged += BubblePropertyChanged(nameof(RespectSnippingToolFolder));
        InterceptWinShiftS.PropertyChanged += BubblePropertyChanged(nameof(InterceptWinShiftS));
        TelemetryEnabled.PropertyChanged += BubblePropertyChanged(nameof(TelemetryEnabled));
        ActivationShortcut.PropertyChanged += BubblePropertyChanged(nameof(ActivationShortcut));

        _perAppOverrides.CollectionChanged += OnCollectionChanged;
        _customRules.CollectionChanged += OnCollectionChanged;

        // Don't auto-load on construct — callers may want to seed defaults
        // explicitly first (and unit tests need the construct-without-load
        // path). Use Reload() to load from disk; Save() to persist.
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc/>
    public int SchemaVersion => CurrentSchemaVersion;

    /// <inheritdoc/>
    public SettingItem<bool> Enabled { get; }

    /// <inheritdoc/>
    public SettingItem<BundleId> RedactionBundle { get; }

    /// <inheritdoc/>
    public SettingItem<string> FilenameTemplate { get; }

    /// <inheritdoc/>
    public SettingItem<bool> RespectSnippingToolFolder { get; }

    /// <inheritdoc/>
    public SettingItem<bool> InterceptWinShiftS { get; }

    /// <inheritdoc/>
    public SettingItem<bool> TelemetryEnabled { get; }

    /// <inheritdoc/>
    public SettingItem<HotkeyDescriptor> ActivationShortcut { get; }

    /// <inheritdoc/>
    public IList<AppOverride> PerAppOverrides => _perAppOverrides;

    /// <inheritdoc/>
    public IList<UserRule> CustomRules => _customRules;

    /// <summary>The on-disk path this instance reads / writes.</summary>
    public string Path => _path;

    /// <summary>Default settings path: <c>%LOCALAPPDATA%\SnipSnap\settings.json</c>.</summary>
    public static string DefaultPath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return System.IO.Path.Combine(localAppData, "SnipSnap", "settings.json");
    }

    /// <summary>
    /// Apply first-run defaults: Strict bundle, well-known TrustMode/HighRedaction
    /// app overrides per Story 2.3, default filename template. Idempotent —
    /// any prior in-memory state is replaced.
    /// </summary>
    public void ApplyDefaults()
    {
        Enabled.Value = true;
        RedactionBundle.Value = BundleId.Strict;
        FilenameTemplate.Value = UserSettingsDefaults.FilenameTemplate;
        RespectSnippingToolFolder.Value = true;
        InterceptWinShiftS.Value = true;
        TelemetryEnabled.Value = true;
        ActivationShortcut.Value = HotkeyDescriptor.Default;

        _perAppOverrides.Clear();
        foreach (var ov in UserSettingsDefaults.AllDefaults)
        {
            _perAppOverrides.Add(ov);
        }

        _customRules.Clear();
    }

    /// <inheritdoc/>
    public void Reload()
    {
        if (!File.Exists(_path))
        {
            ApplyDefaults();
            return;
        }

        try
        {
            using var stream = File.OpenRead(_path);
            var dto = JsonSerializer.Deserialize<UserSettingsDto>(stream, JsonOptions);
            if (dto is null)
            {
                ApplyDefaults();
                return;
            }

            ApplyFromDto(dto);
        }
        catch (Exception)
        {
            // Corrupt file → fall back to defaults rather than crashing the
            // app on launch. This is the only fail-closed path that touches
            // settings; everything else throws.
            ApplyDefaults();
        }
    }

    /// <inheritdoc/>
    public void Save()
    {
        var dir = System.IO.Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var dto = ToDto();
        var tempPath = _path + ".tmp";
        try
        {
            using (var stream = File.Create(tempPath))
            {
                JsonSerializer.Serialize(stream, dto, JsonOptions);
            }

            // File.Move with overwrite is atomic on NTFS for files in the
            // same volume.
            File.Move(tempPath, _path, overwrite: true);
        }
        catch
        {
            // Clean up temp file on failure; rethrow so the caller (the
            // ViewModel) can surface a degraded-mode UI message.
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch
            {
            }

            throw;
        }
    }

    /// <summary>Test surface — round-trip via JSON without touching disk.</summary>
    internal string ToJson() => JsonSerializer.Serialize(ToDto(), JsonOptions);

    /// <summary>Test surface — load from a JSON string without touching disk.</summary>
    internal void LoadFromJson(string json)
    {
        var dto = JsonSerializer.Deserialize<UserSettingsDto>(json, JsonOptions)
            ?? throw new InvalidDataException("Settings JSON deserialized to null.");
        ApplyFromDto(dto);
    }

    private UserSettingsDto ToDto()
    {
        return new UserSettingsDto
        {
            SchemaVersion = CurrentSchemaVersion,
            Enabled = Enabled.Value,
            ActivationShortcut = ActivationShortcut.Value,
            RedactionBundle = RedactionBundle.Value.ToString(),
            FilenameTemplate = FilenameTemplate.Value,
            RespectSnippingToolFolder = RespectSnippingToolFolder.Value,
            PerAppOverrides = SerializeOverrides(),
            CustomRules = SerializeUserRules(),
            TelemetryEnabled = TelemetryEnabled.Value,
            InterceptWinShiftS = InterceptWinShiftS.Value,
        };
    }

    private void ApplyFromDto(UserSettingsDto dto)
    {
        Enabled.Value = dto.Enabled;
        ActivationShortcut.Value = dto.ActivationShortcut ?? HotkeyDescriptor.Default;
        RedactionBundle.Value = ParseBundleId(dto.RedactionBundle);
        FilenameTemplate.Value = string.IsNullOrEmpty(dto.FilenameTemplate)
            ? UserSettingsDefaults.FilenameTemplate
            : dto.FilenameTemplate;
        RespectSnippingToolFolder.Value = dto.RespectSnippingToolFolder;
        TelemetryEnabled.Value = dto.TelemetryEnabled;
        InterceptWinShiftS.Value = dto.InterceptWinShiftS;

        _perAppOverrides.Clear();
        if (dto.PerAppOverrides is not null)
        {
            foreach (var entry in dto.PerAppOverrides)
            {
                _perAppOverrides.Add(new AppOverride(
                    entry.ProcessName ?? string.Empty,
                    string.IsNullOrEmpty(entry.WindowClass) ? null : entry.WindowClass,
                    ParseOverrideKind(entry.Kind)));
            }
        }

        _customRules.Clear();
        if (dto.CustomRules is not null)
        {
            foreach (var entry in dto.CustomRules)
            {
                if (string.IsNullOrEmpty(entry.Pattern) || string.IsNullOrEmpty(entry.Name))
                {
                    continue;
                }

                try
                {
                    var rule = new UserRule(
                        entry.Name,
                        new System.Text.RegularExpressions.Regex(entry.Pattern, System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromMilliseconds(100)),
                        entry.Replacement ?? "[REDACTED]",
                        entry.ReplaceWholeTitle);
                    _customRules.Add(rule);
                }
                catch
                {
                    // Skip malformed user rules; they'll surface as missing
                    // in the Custom-bundle settings UI.
                }
            }
        }
    }

    private List<PerAppOverrideDto> SerializeOverrides()
    {
        var list = new List<PerAppOverrideDto>(_perAppOverrides.Count);
        foreach (var ov in _perAppOverrides)
        {
            list.Add(new PerAppOverrideDto
            {
                ProcessName = ov.ProcessName,
                WindowClass = ov.WindowClass,
                Kind = ov.Kind.ToString(),
            });
        }

        return list;
    }

    private List<UserRuleDto> SerializeUserRules()
    {
        var list = new List<UserRuleDto>(_customRules.Count);
        foreach (var r in _customRules)
        {
            list.Add(new UserRuleDto
            {
                Name = r.Name,
                Pattern = r.Pattern.ToString(),
                Replacement = r.Replacement,
                ReplaceWholeTitle = r.ReplaceWholeTitle,
            });
        }

        return list;
    }

    private static BundleId ParseBundleId(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return BundleId.Strict;
        }

        return Enum.TryParse<BundleId>(raw, ignoreCase: true, out var parsed)
            ? parsed
            : BundleId.Strict;
    }

    private static OverrideKind ParseOverrideKind(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return OverrideKind.TrustMode;
        }

        return Enum.TryParse<OverrideKind>(raw, ignoreCase: true, out var parsed)
            ? parsed
            : OverrideKind.TrustMode;
    }

    private PropertyChangedEventHandler BubblePropertyChanged(string outerName)
    {
        return (_, _) => OnPropertyChanged(outerName);
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (ReferenceEquals(sender, _perAppOverrides))
        {
            OnPropertyChanged(nameof(PerAppOverrides));
        }
        else if (ReferenceEquals(sender, _customRules))
        {
            OnPropertyChanged(nameof(CustomRules));
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>JSON DTO matching the canonical settings.json shape.</summary>
    private sealed class UserSettingsDto
    {
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        public bool Enabled { get; set; } = true;

        public HotkeyDescriptor? ActivationShortcut { get; set; }

        public string? RedactionBundle { get; set; } = "Strict";

        public string? FilenameTemplate { get; set; } = UserSettingsDefaults.FilenameTemplate;

        public bool RespectSnippingToolFolder { get; set; } = true;

        public List<PerAppOverrideDto>? PerAppOverrides { get; set; }

        public List<UserRuleDto>? CustomRules { get; set; }

        public bool TelemetryEnabled { get; set; } = true;

        public bool InterceptWinShiftS { get; set; } = true;
    }

    private sealed class PerAppOverrideDto
    {
        public string? ProcessName { get; set; }

        public string? WindowClass { get; set; }

        public string? Kind { get; set; }
    }

    private sealed class UserRuleDto
    {
        public string? Name { get; set; }

        public string? Pattern { get; set; }

        public string? Replacement { get; set; }

        public bool ReplaceWholeTitle { get; set; }
    }
}
