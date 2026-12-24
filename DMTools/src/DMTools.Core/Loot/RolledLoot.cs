using DMTools.Domain.Loot;
using DMTools.Domain.Spells;

namespace DMTools.Core.Loot;

/// <summary>One line of rolled loot: coins, an item (or just a name), or a spell scroll with its spell.</summary>
public sealed record RolledLoot
{
    public string Name { get; init; } = "";

    /// <summary>The item of the library, when the line is one.</summary>
    public Item? Item { get; init; }

    /// <summary>The spell written on a spell scroll.</summary>
    public Spell? Spell { get; init; }

    /// <summary>"cp", "sp", "ep", "gp" or "pp" for coins (<see cref="Quantity"/> is then the number of coins); empty otherwise.</summary>
    public string Coin { get; init; } = "";

    public int Quantity { get; init; }

    /// <summary>The value of one in gold pieces, when it is not the item's own (gems and art objects of the DMG tables, coins).</summary>
    public decimal? UnitValueGp { get; init; }

    public bool IsCoins() => Coin.Length > 0;
}
