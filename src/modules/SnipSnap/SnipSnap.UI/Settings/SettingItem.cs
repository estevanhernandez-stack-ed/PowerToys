// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Per spec.md > Components > SS-3.2. Mirrors PowerOCR/Settings/SettingItem`1.cs
// shape — a generic INPC-aware wrapper around a single setting value so
// XAML bindings update reactively when any field changes.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SnipSnap.UI.Settings;

/// <summary>
/// Generic INPC wrapper around a single setting value. <see cref="Value"/>
/// raises <see cref="PropertyChanged"/> on assignment so XAML two-way bindings
/// stay reactive without each setting needing its own backing-field plumbing.
/// </summary>
/// <typeparam name="T">The setting value type. Must be JSON-roundtrippable
/// via <c>System.Text.Json</c>.</typeparam>
public sealed class SettingItem<T> : INotifyPropertyChanged
{
    private T _value;

    public SettingItem(T initialValue)
    {
        _value = initialValue;
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The current value. Setting a different value (via the
    /// <see cref="EqualityComparer{T}.Default"/> equality probe) raises
    /// <see cref="PropertyChanged"/>.</summary>
    public T Value
    {
        get => _value;
        set
        {
            if (EqualityComparer<T>.Default.Equals(_value, value))
            {
                return;
            }

            _value = value;
            OnPropertyChanged();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Raised whenever <see cref="Value"/> changes. Distinct from
    /// <see cref="PropertyChanged"/> for callers that want a strongly-typed
    /// hookpoint (the parent <see cref="UserSettings"/> uses this to trigger
    /// auto-save on any change).</summary>
    public event EventHandler? ValueChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
