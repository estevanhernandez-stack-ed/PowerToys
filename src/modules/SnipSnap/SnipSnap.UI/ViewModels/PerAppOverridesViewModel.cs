// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-3.2 + SS-2.3. Bound to
// Views\PerAppOverridesPage.xaml. The page presents an editable list of
// per-app override rows — each row carries a bare process name, an optional
// window-class disambiguator, and an OverrideKind.
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using SnipSnap.Redaction;
using SnipSnap.UI.Settings;

namespace SnipSnap.UI.ViewModels;

/// <summary>
/// One row of the per-app-overrides DataGrid. INPC so XAML bindings refresh
/// when the user edits the row in-place.
/// </summary>
public sealed class AppOverrideRow : ViewModelBase
{
    private string _processName = string.Empty;
    private string? _windowClass;
    private OverrideKind _kind = OverrideKind.TrustMode;

    public AppOverrideRow()
    {
    }

    public AppOverrideRow(AppOverride source)
    {
        _processName = source.ProcessName;
        _windowClass = source.WindowClass;
        _kind = source.Kind;
    }

    public string ProcessName
    {
        get => _processName;
        set => Set(ref _processName, value);
    }

    public string? WindowClass
    {
        get => _windowClass;
        set => Set(ref _windowClass, value);
    }

    public OverrideKind Kind
    {
        get => _kind;
        set => Set(ref _kind, value);
    }

    /// <summary>Project this row back to a value-typed <see cref="AppOverride"/>.</summary>
    public AppOverride ToAppOverride()
    {
        return new AppOverride(
            string.IsNullOrWhiteSpace(_processName) ? string.Empty : _processName.Trim(),
            string.IsNullOrWhiteSpace(_windowClass) ? null : _windowClass.Trim(),
            _kind);
    }
}

/// <summary>
/// ViewModel for the per-app-overrides page. Surfaces the live row list +
/// add/remove commands.
/// </summary>
public sealed class PerAppOverridesViewModel : ViewModelBase
{
    private readonly IUserSettings _settings;
    private AppOverrideRow? _selectedRow;

    public PerAppOverridesViewModel(IUserSettings settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        Rows = new ObservableCollection<AppOverrideRow>();
        ReloadRows();

        AddCommand = new RelayCommand(Add);
        RemoveCommand = new RelayCommand(Remove, _ => _selectedRow is not null);
        SaveCommand = new RelayCommand(Save);
        ResetCommand = new RelayCommand(Reset);
    }

    /// <summary>The live row collection. Bound to the page's DataGrid.</summary>
    public ObservableCollection<AppOverrideRow> Rows { get; }

    public AppOverrideRow? SelectedRow
    {
        get => _selectedRow;
        set
        {
            if (Set(ref _selectedRow, value))
            {
                RemoveCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public RelayCommand AddCommand { get; }

    public RelayCommand RemoveCommand { get; }

    public RelayCommand SaveCommand { get; }

    public RelayCommand ResetCommand { get; }

    /// <summary>Sync row state back into <c>IUserSettings.PerAppOverrides</c>
    /// and persist. Throws nothing (settings.Save catches).</summary>
    public void Save()
    {
        _settings.PerAppOverrides.Clear();
        foreach (var row in Rows)
        {
            _settings.PerAppOverrides.Add(row.ToAppOverride());
        }

        try
        {
            _settings.Save();
        }
        catch
        {
            // Surface to the host's degraded-mode banner; never throw to
            // the binding pipeline.
        }
    }

    /// <summary>Re-read rows from <c>IUserSettings.PerAppOverrides</c>.</summary>
    public void ReloadRows()
    {
        Rows.Clear();
        foreach (var ov in _settings.PerAppOverrides)
        {
            Rows.Add(new AppOverrideRow(ov));
        }
    }

    private void Add()
    {
        Rows.Add(new AppOverrideRow
        {
            ProcessName = "newapp.exe",
            WindowClass = null,
            Kind = OverrideKind.TrustMode,
        });
    }

    private void Remove(object? _)
    {
        if (_selectedRow is null)
        {
            return;
        }

        Rows.Remove(_selectedRow);
        SelectedRow = null;
    }

    private void Reset()
    {
        Rows.Clear();
        foreach (var ov in UserSettingsDefaults.AllDefaults)
        {
            Rows.Add(new AppOverrideRow(ov));
        }
    }
}
