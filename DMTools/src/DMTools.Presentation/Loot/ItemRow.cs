using DMTools.Domain.Loot;

namespace DMTools.Presentation.Loot;

/// <summary>An item in the item list: its name, "Rare · Wondrous Item · attunement · DMG", and its value.</summary>
public sealed record ItemRow(Item Item)
{
    public string Name => Item.Name;

    /// <summary>The rarity of a magic item (its colour); empty for a mundane one.</summary>
    public string Rarity => Item.IsMagic ? Item.Rarity : "";

    /// <summary>What follows the rarity: the category, "attunement", the source.</summary>
    public string Summary => string.Join(" · ", new[] { Item.Category, Item.RequiresAttunement ? "attunement" : "", Item.Source }.Where(part => part.Length > 0));

    /// <summary>The summary as it follows the rarity on the line: " · Wondrous Item · DMG", or without the dot when there is no rarity.</summary>
    public string SummaryAfterRarity => (Rarity.Length > 0 && Summary.Length > 0 ? " · " : "") + Summary;

    /// <summary>"1,000 gp"; empty when unknown.</summary>
    public string ValueText => Item.ValueGp is { } value ? LootText.Gold(value) : "";
}
