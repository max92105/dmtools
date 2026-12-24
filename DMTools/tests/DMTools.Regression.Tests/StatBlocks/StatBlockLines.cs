using System.Text.RegularExpressions;

namespace DMTools.Regression.Tests.StatBlocks;

/// <summary>
/// A stat block page with each block element on its own line, so that a difference with the approved file shows as the
/// lines it changes (the page itself is one long line).
/// </summary>
internal static partial class StatBlockLines
{
    public static string Of(string html) => BlockStart().Replace(html, "\n");

    [GeneratedRegex(@"(?<=.)(?=<(?:div|h1|h2|h3|hr|table|tr)\b)")]
    private static partial Regex BlockStart();
}
