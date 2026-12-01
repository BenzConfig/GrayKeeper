using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace GrayKeeper.Converters;

public class ZeroToEmptyConverter : IValueConverter
{
    public object Convert(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        if (value is decimal decimalValue)
        {
            return decimalValue == 0
                ? ""
                : decimalValue.ToString(
                    "#,##0.##",
                    CultureInfo.GetCultureInfo("ru-RU"));
        }

        return value?.ToString() ?? "";
    }

    public object ConvertBack(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        if (value is not string text)
            return DependencyProperty.UnsetValue;

        text = text.Trim();

        if (string.IsNullOrWhiteSpace(text))
            return 0m;

        text = text.Replace('.', ',');

        if (decimal.TryParse(
            text,
            NumberStyles.Number,
            CultureInfo.GetCultureInfo("ru-RU"),
            out var result))
        {
            return result;
        }

        return DependencyProperty.UnsetValue;
    }
}
