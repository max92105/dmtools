namespace DMTools.Presentation.Editing;

/// <summary>The suggestions of a free-text field.</summary>
public static class Choices
{
    /// <summary>
    /// The usual values, with the current one added when it is not among them (ignoring case): a value from old data or
    /// typed by the user is shown, and kept.
    /// </summary>
    /// <summary>The usual value <paramref name="typed"/> is, ignoring case ("str" is "STR"); otherwise what was typed.</summary>
    public static string Matching(string typed, IEnumerable<string> usual) =>
        usual.FirstOrDefault(value => string.Equals(value, typed, StringComparison.OrdinalIgnoreCase)) ?? typed;

    public static IReadOnlyList<string> With(IEnumerable<string> usual, string current)
    {
        ArgumentNullException.ThrowIfNull(usual);
        List<string> choices = [.. usual];
        if (current.Length > 0 && !choices.Contains(current, StringComparer.OrdinalIgnoreCase))
        {
            choices.Add(current);
        }

        return choices;
    }
}
