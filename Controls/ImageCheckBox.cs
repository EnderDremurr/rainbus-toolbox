using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace RainbusToolbox.Controls;

public class ImageCheckBox : CheckBox
{
    public static readonly StyledProperty<double> IndicatorSizeProperty =
        AvaloniaProperty.Register<ImageCheckBox, double>(
            nameof(IndicatorSize), 30);

    public static readonly StyledProperty<IImage?> IconProperty =
        AvaloniaProperty.Register<ImageCheckBox, IImage?>(
            nameof(Icon));

    public double IndicatorSize
    {
        get => GetValue(IndicatorSizeProperty);
        set => SetValue(IndicatorSizeProperty, value);
    }

    public IImage? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }
}