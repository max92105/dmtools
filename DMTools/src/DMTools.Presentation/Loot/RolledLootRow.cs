using System.Globalization;
using DMTools.Core.Loot;
using DMTools.Domain.Spells;

namespace DMTools.Presentation.Loot;

/// <summary>A line of the rolled loot: "2×  Potion of Healing  Common  100 gp", or "1,250 gp".</summary>
public sealed record RolledLootRow(KeptLoot Kept)
{
    public string Name => Kept.Loot.Name;

    public bool IsCoins => Kept.Loot.IsCoins();

    /// <summary>"1,250 gp" for coins, "2×" for anything else.</summary>
    public string QuantityText => IsCoins
        ? Kept.Quantity.ToString("#,0", CultureInfo.InvariantCulture) + " " + Kept.Loot.Coin
        : Kept.Quantity.ToString(CultureInfo.InvariantCulture) + "×";

    /// <summary>The rarity of a magic item; empty otherwise.</summary>
    public string Rarity => Kept.Loot.Item is { IsMagic: true } item ? item.Rarity : "";

    /// <summary>What it is worth in all; empty when unknown, and for gold pieces (their amount says it).</summary>
    public string ValueText => Kept.TotalValueGp is { } value && Kept.Loot.Coin != Coins.Gold ? LootText.Gold(value) : "";

    public Spell? Spell => Kept.Loot.Spell;

    /// <summary>The line as text, for Copy: "2 × Potion of Healing (Common, 100 gp)".</summary>
    public string AsText()
    {
        if (IsCoins)
        {
            return QuantityText;
        }

        List<string> extra = [];
        if (Kept.Loot.Item is { IsMagic: true } item)
        {
            extra.Add(item.Rarity + (item.RequiresAttunement ? ", attunement" : ""));
        }

        if (Kept.TotalValueGp is { } value)
        {
            extra.Add(LootText.Gold(value));
        }

        return (Kept.Quantity > 1 ? Kept.Quantity + " × " : "") + Name + (extra.Count > 0 ? " (" + string.Join(", ", extra) + ")" : "");
    }
}
