using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace RainbusToolbox.Utilities.Converters;

public class CheckedToBrushConverter : IValueConverter
{
    private static readonly IBrush White = Brushes.White;
    private static readonly IBrush Black = Brushes.Black;

    public object Convert(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
    {
        return value is true ? Black : White;
    }

    public object ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}