using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BloodSaved.Models
{
  /// <summary>One editable number of the Stats page. The number itself lives in the view model.</summary>
  public class StatFieldModel : ObservableObject
  {
    private const decimal DefaultMaximum = 999999999m;

    private readonly Func<double> _get;
    private readonly Action<double> _set;
    private readonly Func<double>? _maximum;
    private readonly Func<int>? _increment;
    private readonly Func<bool>? _isVisible;
    private double _savedValue;

    /// <summary>The view model property that holds the number.</summary>
    public string PropertyName { get; }

    public string Label { get; }

    public int Increment => _increment == null ? 1 : _increment();

    public bool IsVisible => _isVisible == null || _isVisible();

    public int Decimals { get; }

    public decimal Maximum => _maximum == null ? DefaultMaximum : (decimal)_maximum();

    public decimal? Value
    {
      get => (decimal)_get();
      set
      {
        if (value.HasValue && Math.Round(value.Value, Decimals) != Math.Round((decimal)_get(), Decimals))
        {
          _set((double)Math.Clamp(value.Value, 0m, Maximum));
        }
      }
    }

    public bool IsModified => _get() != _savedValue;

    public string? SavedText => IsModified
      ? $"was {_savedValue.ToString($"N{Decimals}", CultureInfo.CurrentCulture)}"
      : null;

    public IRelayCommand IncreaseCommand { get; }

    public IRelayCommand DecreaseCommand { get; }

    public StatFieldModel(string propertyName,
      string label,
      Func<double> get,
      Action<double> set,
      Func<int>? increment = null,
      int decimals = 0,
      Func<double>? maximum = null,
      Func<bool>? isVisible = null)
    {
      PropertyName = propertyName;
      Label = label;
      Decimals = decimals;
      _get = get;
      _set = set;
      _maximum = maximum;
      _increment = increment;
      _isVisible = isVisible;
      IncreaseCommand = new RelayCommand(() => Value = Math.Max((decimal)_get(), Math.Min((decimal)_get() + Increment, Maximum)));
      DecreaseCommand = new RelayCommand(() => Value = Math.Max((decimal)_get() - Increment, 0m));
    }

    public void AcceptChanges()
    {
      _savedValue = _get();
      Refresh();
    }

    public void Refresh()
    {
      OnPropertyChanged(nameof(IsVisible));
      OnPropertyChanged(nameof(Maximum));
      OnPropertyChanged(nameof(Value));
      OnPropertyChanged(nameof(IsModified));
      OnPropertyChanged(nameof(SavedText));
    }
  }
}