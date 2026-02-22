using System.Globalization;
using System.Windows.Data;

namespace TeleCity.WPF.Services;

public class LanguageDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string langCode)
        {
            return langCode switch
            {
                "de" => "Deutsch",
                "en" => "English",
                _ => langCode
            };
        }
        return value?.ToString() ?? string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string langName)
        {
            return langName switch
            {
                "Deutsch" => "de",
                "English" => "en",
                _ => langName
            };
        }
        return value;
    }
}
