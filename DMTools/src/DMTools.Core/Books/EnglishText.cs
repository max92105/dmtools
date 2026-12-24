namespace DMTools.Core.Books;

/// <summary>Small rules of written English the books follow.</summary>
internal static class EnglishText
{
    private const string Vowels = "aeiou";

    /// <summary>"8th" / "8th and 12th" / "8th, 12th, and 16th".</summary>
    public static string JoinWithAnd(IReadOnlyList<string> items) => items.Count switch
    {
        0 => "",
        1 => items[0],
        2 => items[0] + " and " + items[1],
        _ => string.Join(", ", items.Take(items.Count - 1)) + ", and " + items[^1],
    };

    /// <summary>"Primal Path" → "Primal Paths", "Artificer Specialty" → "Artificer Specialties".</summary>
    public static string Plural(string title)
    {
        title = title.Trim();
        if (title.Length == 0 || title.EndsWith('s') || title.EndsWith('S'))
        {
            return title;
        }

        bool endsWithConsonantAndY = title.Length > 1
            && char.ToLowerInvariant(title[^1]) == 'y'
            && !Vowels.Contains(char.ToLowerInvariant(title[^2]), StringComparison.Ordinal);
        return endsWithConsonantAndY ? title[..^1] + "ies" : title + "s";
    }

    /// <summary>"a" or "an", from the first letter of the (lower case) word.</summary>
    public static string Article(string word) =>
        word.Length > 0 && Vowels.Contains(word[0], StringComparison.Ordinal) ? "an" : "a";

    public static string Capitalize(string text) =>
        text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>Lowers the first letter, unless the word is an abbreviation ("AC").</summary>
    public static string Uncapitalize(string text) =>
        text.Length == 0 || (text.Length > 1 && char.IsUpper(text[1])) ? text : char.ToLowerInvariant(text[0]) + text[1..];
}
