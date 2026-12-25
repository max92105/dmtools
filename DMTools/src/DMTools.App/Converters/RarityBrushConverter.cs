using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using DMTools.Domain.Loot;

namespace DMTools.App.Converters;

/// <summary>The colour of an item's rarity, as DM Tools 1.x shows it (Theme/Palette.axaml, "Rarity" brushes); faint for any other.</summary>
internal sealed class RarityBrushConverter : IValueConverter
{
    public static RarityBrushConverter Instance { get; } = new();

    private static readonly Dictionary<string, string> BrushKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        [Rarities.Common] = "RarityCommonBrush",
        [Rarities.Uncommon] = "RarityUncommonBrush",
        [Rarities.Rare] = "RarityRareBrush",
        [Rarities.VeryRare] = "RarityVeryRareBrush",
        [Rarities.Legendary] = "RarityLegendaryBrush",
        [Rarities.Artifact] = "RarityArtifactBrush",
    };

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        string key = value is string rarity && BrushKeys.TryGetValue(rarity, out string? found) ? found : "TextFaintBrush";
        return Application.Current?.TryGetResource(key, Application.Current.ActualThemeVariant, out object? brush) == true ? brush as IBrush : null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
