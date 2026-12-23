namespace DMTools.Domain.Monsters;

/// <summary>One armor class of a monster ("15 (natural armor)"); the first one is its main armor class.</summary>
public sealed class ArmorClassEntry : IMonsterPart, IOrdered
{
    /// <summary>The label of an armor class shown without a label.</summary>
    public const string DefaultLabel = "Default";

    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid MonsterId { get; set; }

    /// <summary>"natural armor", "with mage armor"...; <see cref="DefaultLabel"/> for none.</summary>
    public string Label { get; set; } = DefaultLabel;

    public int Value { get; set; }

    /// <summary>Position in the stat block (0 first).</summary>
    public int SortOrder { get; set; }

    /// <summary>A monster's main armor class: the value of its first entry, or null when it has none.</summary>
    public static int? MainValueOf(IEnumerable<ArmorClassEntry> entries) =>
        entries.OrderBy(entry => entry.SortOrder).FirstOrDefault()?.Value;
}
