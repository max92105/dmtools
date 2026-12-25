namespace DMTools.Domain.Loot;

/// <summary>The rarities of the items, in the order of the books.</summary>
public static class Rarities
{
    public const string Common = "Common";
    public const string Uncommon = "Uncommon";
    public const string Rare = "Rare";
    public const string VeryRare = "Very Rare";
    public const string Legendary = "Legendary";
    public const string Artifact = "Artifact";
    public const string Varies = "Varies";
    public const string UnknownMagic = "Unknown (Magic)";

    /// <summary>A mundane item: not magic.</summary>
    public const string Mundane = "Mundane";

    /// <summary>The rarities the item filters offer.</summary>
    public static IReadOnlyList<string> Filters { get; } = [Common, Uncommon, Rare, VeryRare, Legendary, Artifact, Varies, Mundane];

    /// <summary>The rarities the item editor offers.</summary>
    public static IReadOnlyList<string> Choices { get; } = [Common, Uncommon, Rare, VeryRare, Legendary, Artifact, Varies, UnknownMagic, Mundane];

    /// <summary>Every rarity but Mundane is magic.</summary>
    public static bool IsMagic(string rarity) => !string.Equals(rarity, Mundane, StringComparison.OrdinalIgnoreCase);
}
