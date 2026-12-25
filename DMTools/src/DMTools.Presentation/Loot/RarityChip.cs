using CommunityToolkit.Mvvm.ComponentModel;

namespace DMTools.Presentation.Loot;

/// <summary>A rarity the item list can be narrowed to (any number of them ticked; none ticked: every rarity).</summary>
public sealed partial class RarityChip(string rarity) : ObservableObject
{
    public string Rarity { get; } = rarity;

    [ObservableProperty]
    public partial bool IsChecked { get; set; }
}
