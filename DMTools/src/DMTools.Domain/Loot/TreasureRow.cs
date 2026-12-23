namespace DMTools.Domain.Loot;

/// <summary>A d100 range of a treasure table and what it gives.</summary>
public sealed record TreasureRow
{
    public int Min { get; init; }

    public int Max { get; init; }

    /// <summary>
    /// Coins by denomination ("cp" → "4d6*100"). A <see cref="Dictionary{TKey, TValue}"/> because LiteDB cannot fill a
    /// read-only dictionary.
    /// </summary>
    public Dictionary<string, string> Coins { get; init; } = [];

    /// <summary>Gemstones: <see cref="TreasureRoll.Type"/> is their value in gp ("50"); null when none.</summary>
    public TreasureRoll? Gems { get; init; }

    /// <summary>Art objects: <see cref="TreasureRoll.Type"/> is their value in gp ("250"); null when none.</summary>
    public TreasureRoll? ArtObjects { get; init; }

    /// <summary>Rolls on the magic item tables: <see cref="TreasureRoll.Type"/> is the table letter ("A" to "I").</summary>
    public IReadOnlyList<TreasureRoll> MagicItems { get; init; } = [];
}
