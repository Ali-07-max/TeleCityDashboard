using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace TeleCity.WPF.Converters;

[ValueConversion(typeof(bool), typeof(Visibility))]
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type _, object __, CultureInfo ___) =>
        value is true ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type _, object __, CultureInfo ___) =>
        value is Visibility.Visible;
}

[ValueConversion(typeof(bool), typeof(Visibility))]
public class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type _, object __, CultureInfo ___) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object value, Type _, object __, CultureInfo ___) =>
        value is Visibility.Collapsed;
}

[ValueConversion(typeof(bool), typeof(bool))]
public class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type _, object __, CultureInfo ___) =>
        value is bool b && !b;
    public object ConvertBack(object value, Type _, object __, CultureInfo ___) =>
        value is bool b && !b;
}

/// <summary>long cents → Green brush if >= 0, Red if negative</summary>
[ValueConversion(typeof(long), typeof(Brush))]
public class CentsToColorConverter : IValueConverter
{
    private static readonly SolidColorBrush Green = new(Color.FromRgb(27, 94, 32));
    private static readonly SolidColorBrush Red   = new(Color.FromRgb(183, 28, 28));
    private static readonly SolidColorBrush Black = new(Color.FromRgb(33, 33, 33));

    static CentsToColorConverter()
    {
        Green.Freeze(); Red.Freeze(); Black.Freeze();
    }

    public object Convert(object value, Type _, object __, CultureInfo ___)
    {
        if (value is long cents) return cents < 0 ? Red : Green;
        return Black;
    }
    public object ConvertBack(object value, Type _, object __, CultureInfo ___) =>
        throw new NotImplementedException();
}

/// <summary>null → Collapsed, non-null → Visible</summary>
[ValueConversion(typeof(object), typeof(Visibility))]
public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type _, object __, CultureInfo ___) =>
        value != null ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type _, object __, CultureInfo ___) =>
        throw new NotImplementedException();
}

/// <summary>null → false, non-null → true (for IsEnabled bindings)</summary>
[ValueConversion(typeof(object), typeof(bool))]
public class NullToBoolConverter : IValueConverter
{
    public object Convert(object value, Type _, object __, CultureInfo ___) =>
        value != null;
    public object ConvertBack(object value, Type _, object __, CultureInfo ___) =>
        throw new NotImplementedException();
}

/// <summary>long cents → formatted string "1.234,56 €" or "(1.234,56 €)" for negative</summary>
[ValueConversion(typeof(long), typeof(string))]
public class CentsToEuroConverter : IValueConverter
{
    private static readonly CultureInfo De = new("de-DE");

    public object Convert(object value, Type _, object __, CultureInfo ___)
    {
        if (value is long cents)
        {
            var v = cents / 100m;
            return v < 0
                ? $"({Math.Abs(v).ToString("N2", De)} €)"
                : $"{v.ToString("N2", De)} €";
        }
        return "0,00 €";
    }

    public object ConvertBack(object value, Type _, object __, CultureInfo ___) =>
        throw new NotImplementedException();
}

/// <summary>int count → Visibility (Visible if > 0, Collapsed if 0)</summary>
[ValueConversion(typeof(int), typeof(Visibility))]
public class CountToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type _, object __, CultureInfo ___) =>
        value is int count && count > 0 ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type _, object __, CultureInfo ___) =>
        throw new NotImplementedException();
}

/// <summary>long cents ↔ string for dynamic input fields (no € symbol, just number)</summary>
[ValueConversion(typeof(long), typeof(string))]
public class CentsToStringConverter : IValueConverter
{
    private static readonly CultureInfo De = new("de-DE");

    public object Convert(object value, Type _, object __, CultureInfo ___)
    {
        if (value is long cents)
        {
            var v = cents / 100m;
            return v == 0 ? "0" : v.ToString("N2", De).Replace(",00", "");
        }
        return "0";
    }

    public object ConvertBack(object value, Type _, object __, CultureInfo ___)
    {
        if (value is string str && !string.IsNullOrWhiteSpace(str))
        {
            try
            {
                // Handle German number format
                var normalized = str.Trim().Replace(",", ".");
                if (decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var dec))
                {
                    return (long)Math.Round(dec * 100);
                }
            }
            catch { }
        }
        return 0L;
    }
}
