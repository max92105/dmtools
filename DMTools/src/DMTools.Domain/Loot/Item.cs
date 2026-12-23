namespace DMTools.Domain.Loot;

/// <summary>An item of the item library: magic item, gear, gem, art object...</summary>
public sealed class Item : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "";

    /// <summary>Book the item comes from ("DMG", "XGE"...).</summary>
    public string Source { get; set; } = "";

    /// <summary>Wondrous Item, Weapon, Armor, Potion, Ring, Scroll, Treasure...</summary>
    public string Category { get; set; } = "";

    /// <summary>Common, Uncommon, Rare, Very Rare, Legendary, Artifact, Varies, Mundane...</summary>
    public string Rarity { get; set; } = "";

    public bool IsMagic { get; set; }

    public bool RequiresAttunement { get; set; }

    /// <summary>Who can attune to it ("by a wizard"); empty when any creature can.</summary>
    public string AttunementNote { get; set; } = "";

    /// <summary>Price in gold pieces, when known.</summary>
    public decimal? ValueGp { get; set; }

    /// <summary>Weight in pounds, when known.</summary>
    public decimal? Weight { get; set; }

    /// <summary>A short mechanical summary: damage, AC, charges...</summary>
    public string Properties { get; set; } = "";

    public string Description { get; set; } = "";
}
