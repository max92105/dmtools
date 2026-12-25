using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace DMTools.App.Converters;

/// <summary>A colour stored as "#RRGGBB" (a wave's) as a brush; none when it is not a colour.</summary>
internal sealed class HexBrushConverter : IValueConverter
{
    public static HexBrushConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string text && Color.TryParse(text, out Color color) ? new SolidColorBrush(color) : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
