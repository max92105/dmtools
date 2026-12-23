namespace DMTools.Domain.Monsters;

/// <summary>The alignments of the books, as stat blocks write them.</summary>
public static class Alignments
{
    public static readonly IReadOnlyList<string> All =
    [
        "Lawful Good", "Neutral Good", "Chaotic Good", "Lawful Neutral", "Neutral", "Chaotic Neutral", "Lawful Evil",
        "Neutral Evil", "Chaotic Evil", "Unaligned", "Any Alignment", "Any Chaotic Alignment", "Any Evil Alignment",
        "Any Non-Good Alignment", "Any Non-Lawful Alignment",
    ];
}
