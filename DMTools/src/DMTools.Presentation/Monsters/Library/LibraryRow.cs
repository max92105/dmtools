namespace DMTools.Presentation.Monsters.Library;

/// <summary>An action or a trait in the library's list.</summary>
/// <param name="Index">Its place among the library's entries.</param>
/// <param name="MonsterName">The monster it belongs to; empty for none.</param>
/// <param name="Name">"Bite".</param>
/// <param name="Description">Its whole text.</param>
public sealed record LibraryRow(int Index, string MonsterName, string Name, string Description)
{
    private const int SummaryLength = 160;

    /// <summary>The start of the text, on one line.</summary>
    public string Summary { get; } = SummaryOf(Description);

    private static string SummaryOf(string description)
    {
        string oneLine = description.ReplaceLineEndings(" ").Trim();
        return oneLine.Length <= SummaryLength ? oneLine : oneLine[..SummaryLength].TrimEnd() + "\u2026";
    }
}
