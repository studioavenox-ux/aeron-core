using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Aeron.Desktop.ViewModels;

/// <summary>
/// Minimal MVVM base for AERON's presentation layer.
/// <para>
/// The foundation view models keep their own private <c>SetProperty</c> helpers so their
/// published behaviour stays byte-identical for the existing regression suite. This base
/// exists for the Mission 07 shell and screen view models, which all share the same
/// notification contract.
/// </para>
/// </summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value))
        {
            return false;
        }

        storage = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
