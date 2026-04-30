// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Standard WPF MVVM INotifyPropertyChanged base. Mirrors PowerOCR's
// shape so WPF authors moving between codebases don't trip on subtle
// differences (Set helper sig, CallerMemberName usage, etc.).
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SnipSnap.UI.ViewModels;

/// <summary>
/// INotifyPropertyChanged base for ViewModels. Use <see cref="Set{T}"/> on
/// auto-property setters to bubble property-changed notifications onto the
/// XAML binding system.
/// </summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Replace <paramref name="field"/> with <paramref name="value"/>;
    /// raise <see cref="PropertyChanged"/> when the value changes per the
    /// type's default equality. Returns true when an assignment happened.
    /// </summary>
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        return true;
    }

    /// <summary>Manually raise <see cref="PropertyChanged"/>. Used when a
    /// property's value is computed from sub-ViewModels and there's no
    /// backing field to set.</summary>
    protected void Raise([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
