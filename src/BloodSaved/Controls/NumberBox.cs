using System;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace BloodSaved.Controls
{
  /// <summary>
  /// A text box for a number. It writes <see cref="Value"/> only after the user changed the text, so showing
  /// a value never alters it, even one above <see cref="Maximum"/>.
  /// </summary>
  public class NumberBox : TextBox
  {
    public static readonly StyledProperty<decimal?> ValueProperty =
      AvaloniaProperty.Register<NumberBox, decimal?>(nameof(Value), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<decimal> MaximumProperty =
      AvaloniaProperty.Register<NumberBox, decimal>(nameof(Maximum), 999999999m);

    public static readonly StyledProperty<int> DecimalsProperty =
      AvaloniaProperty.Register<NumberBox, int>(nameof(Decimals));

    //it is styled as a TextBox, so styles find it by this class
    private const string StyleClass = "number";

    protected override Type StyleKeyOverride => typeof(TextBox);

    public decimal? Value
    {
      get => GetValue(ValueProperty);
      set => SetValue(ValueProperty, value);
    }

    public decimal Maximum
    {
      get => GetValue(MaximumProperty);
      set => SetValue(MaximumProperty, value);
    }

    public int Decimals
    {
      get => GetValue(DecimalsProperty);
      set => SetValue(DecimalsProperty, value);
    }

    public NumberBox()
    {
      Classes.Add(StyleClass);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
      base.OnPropertyChanged(change);
      if (change.Property == ValueProperty || change.Property == DecimalsProperty)
      {
        ShowValue();
      }
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
      if (e.Text != null && e.Text.Any(c => !IsNumberCharacter(c)))
      {
        e.Handled = true;
        return;
      }

      base.OnTextInput(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
      if (e.Key == Key.Enter)
      {
        Commit();
        SelectAll();
        e.Handled = true;
        return;
      }

      if (e.Key == Key.Escape)
      {
        ShowValue();
        e.Handled = true;
        return;
      }

      base.OnKeyDown(e);
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
      base.OnLostFocus(e);
      Commit();
    }

    private bool IsNumberCharacter(char c)
    {
      NumberFormatInfo format = CultureInfo.CurrentCulture.NumberFormat;
      return char.IsAsciiDigit(c)
        || format.NumberGroupSeparator.Contains(c)
        || (Decimals > 0 && format.NumberDecimalSeparator.Contains(c));
    }

    private void Commit()
    {
      if (string.Equals(Text ?? string.Empty, FormatValue(), StringComparison.Ordinal))
      {
        return;
      }

      NumberStyles styles = NumberStyles.AllowThousands | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;
      if (Decimals > 0)
      {
        styles |= NumberStyles.AllowDecimalPoint;
      }

      if (decimal.TryParse(Text, styles, CultureInfo.CurrentCulture, out decimal number))
      {
        SetCurrentValue(ValueProperty, Math.Min(number, Maximum));
      }

      ShowValue();
    }

    private void ShowValue()
    {
      SetCurrentValue(TextProperty, FormatValue());
    }

    private string FormatValue()
    {
      return Value?.ToString($"N{Decimals}", CultureInfo.CurrentCulture) ?? string.Empty;
    }
  }
}