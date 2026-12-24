using System.Text.RegularExpressions;

namespace DMTools.Core.Books;

/// <summary>
/// Tidies what is typed in the feat and race editors so it always prints the same way: trimmed lines, single spaces,
/// no space before punctuation, one bullet style ("• "), at most one blank line in a row, and no "Prerequisite:" label
/// typed into the prerequisite. Text that is empty once tidied comes back empty.
/// </summary>
public static partial class EntryTextCleaner
{
    private const string BulletMarker = "• ";

    public static string Name(string text) => Line(text);

    public static string Description(string text)
    {
        List<string> lines = [];
        foreach (string written in text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n'))
        {
            string line = Line(written);

            // "-5 feet" or "*" alone are not bullets: a bullet marker is followed by text.
            if (BulletStart().IsMatch(line) && !NegativeNumber().IsMatch(line))
            {
                line = BulletMarker + BulletStart().Replace(line, "");
            }

            bool repeatsABlankLine = line.Length == 0 && (lines.Count == 0 || lines[^1].Length == 0);
            if (!repeatsABlankLine)
            {
                lines.Add(line);
            }
        }

        while (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return string.Join("\n", lines);
    }

    public static string Prerequisite(string text) =>
        PrerequisiteLabel().Replace(Line(text), "").TrimEnd('.', ' ');

    public static string AbilityIncrease(string text) =>
        PlusNumber().Replace(Line(text), "$1+$2").TrimEnd('.', ' ');

    private static string Line(string text)
    {
        string line = text.Trim();
        line = RepeatedSpaces().Replace(line, " ");
        line = SpaceBeforePunctuation().Replace(line, "$1");
        line = SpaceAfterParenthesis().Replace(line, "(");
        return PlusNumber().Replace(line, "$1+$2");
    }

    [GeneratedRegex(@"[ \t\u00A0]{2,}")]
    private static partial Regex RepeatedSpaces();

    [GeneratedRegex(@"\s+([,.;:!?)])")]
    private static partial Regex SpaceBeforePunctuation();

    [GeneratedRegex(@"\(\s+")]
    private static partial Regex SpaceAfterParenthesis();

    [GeneratedRegex(@"^[•·\-\*]\s*(?=\S)")]
    private static partial Regex BulletStart();

    [GeneratedRegex(@"^-\d")]
    private static partial Regex NegativeNumber();

    /// <summary>"+ 1 Bonus to AC" → "+1 Bonus to AC" at the start of a line or of an increase; "1d6 + 2" is left alone.</summary>
    [GeneratedRegex(@"(^|;\s*|^•\s)\+\s+(\d)")]
    private static partial Regex PlusNumber();

    [GeneratedRegex(@"^prerequisites?\s*:\s*", RegexOptions.IgnoreCase)]
    private static partial Regex PrerequisiteLabel();
}
