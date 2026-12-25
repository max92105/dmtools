using DMTools.Core.Loot;

namespace DMTools.Presentation.Loot;

/// <summary>A result of the rolled loot: what was rolled, and how many of it in all (identical results are merged).</summary>
public sealed record KeptLoot(RolledLoot Loot, int Quantity)
{
    /// <summary>The value of one, in gold pieces, when known (the item's value when the roll gave none).</summary>
    public decimal? UnitValueGp => Loot.UnitValueGp ?? Loot.Item?.ValueGp;

    public decimal? TotalValueGp => UnitValueGp * Quantity;

    /// <summary>The same coin; the same spell on the same scroll; or the same item (or name) at the same value.</summary>
    public bool IsSameAs(RolledLoot other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (Loot.IsCoins() || other.IsCoins())
        {
            return Loot.Coin == other.Coin;
        }

        if (Loot.Spell?.Id != other.Spell?.Id || UnitValueGp != (other.UnitValueGp ?? other.Item?.ValueGp))
        {
            return false;
        }

        return Loot.Item is not null || other.Item is not null
            ? Loot.Item?.Id == other.Item?.Id && Loot.Name == other.Name
            : Loot.Name == other.Name;
    }
}
