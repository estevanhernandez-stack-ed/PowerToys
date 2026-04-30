// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Minimal ICommand implementation so the ViewModels don't drag in MVVM
// Toolkit / Prism / etc. PowerOCR uses the same pattern (its own RelayCommand
// in PowerOCR/Helpers/).
using System;
using System.Windows.Input;

namespace SnipSnap.UI.ViewModels;

/// <summary>
/// Minimal ICommand implementation. Wraps an Action and (optionally) a
/// canExecute predicate. Stateless, so a single instance per command is fine.
/// </summary>
public sealed class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        ArgumentNullException.ThrowIfNull(execute);

        _execute = _ => execute();
        _canExecute = canExecute is null ? null : _ => canExecute();
    }

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        ArgumentNullException.ThrowIfNull(execute);
        _execute = execute;
        _canExecute = canExecute;
    }

    /// <inheritdoc/>
    public event EventHandler? CanExecuteChanged;

    /// <inheritdoc/>
    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;

    /// <inheritdoc/>
    public void Execute(object? parameter) => _execute(parameter);

    /// <summary>Notify the binding system that <see cref="CanExecute"/> may have changed.</summary>
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
