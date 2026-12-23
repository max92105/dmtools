namespace DMTools.Domain.Loot;

/// <summary>
/// A treasure table of the Dungeon Master's Guide for a range of challenge ratings: <see cref="IndividualKind"/>
/// (coins carried by one creature) or <see cref="HoardKind"/> (coins, then a d100 roll for gems, art objects and magic
/// items).
/// </summary>
public sealed class TreasureTable : IEntity
{
    public const string IndividualKind = "Individual";
    public const string HoardKind = "Hoard";

    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary><see cref="IndividualKind"/> or <see cref="HoardKind"/>.</summary>
    public string Kind { get; set; } = "";

    /// <summary>"Challenge 0-4"...</summary>
    public string Name { get; set; } = "";

    public int MinCr { get; set; }

    public int MaxCr { get; set; }

    /// <summary>
    /// Hoard only: coins always found, by denomination ("gp" → "2d6*10"). A <see cref="Dictionary{TKey, TValue}"/>
    /// because LiteDB cannot fill a read-only dictionary.
    /// </summary>
    public Dictionary<string, string> Coins { get; set; } = [];

    /// <summary>The d100 rows.</summary>
    public IReadOnlyList<TreasureRow> Rows { get; set; } = [];
}
