using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>Small helpers for words, as 5e.tools writes them.</summary>
public static partial class FiveEToolsText
{
    /// <summary>1 → "1st", 2 → "2nd", 3 → "3rd", 4 → "4th".</summary>
    public static string Ordinal(int number) => number switch
    {
        1 => "1st",
        2 => "2nd",
        3 => "3rd",
        _ => number.ToString(CultureInfo.InvariantCulture) + "th",
    };

    /// <summary>"ADULT red DRAGON" → "Adult Red Dragon"; null, empty or blank text kept as it is.</summary>
    [return: NotNullIfNotNull(nameof(text))]
    public static string? TitleCase(string? text) =>
        string.IsNullOrWhiteSpace(text) ? text : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(text.Trim().ToLowerInvariant());

    /// <summary>The text trimmed, its first letter in capital.</summary>
    public static string CapitalizeFirst(string? text)
    {
        string trimmed = (text ?? "").Trim();
        return trimmed.Length == 0 ? trimmed : char.ToUpperInvariant(trimmed[0]) + trimmed[1..];
    }

    /// <summary>
    /// The text as the data has it, null included. The shipped database was built leaving out of a document a text the
    /// data does not have (null), and a rebuild must give the same content: the domain types say non-null, so this says why not.
    /// </summary>
    internal static string AsInData(string? text) => text!;

    /// <summary>A text the data does not have, left out of the document (null): see <see cref="AsInData"/>.</summary>
    internal static string NotInData => null!;

    /// <summary>"Goblin (MM)": an entry's name and source, for warnings.</summary>
    internal static string Label(JObject entry) => $"{ValueText(entry["name"])} ({ValueText(entry["source"])})";

    /// <summary>A whole number written the invariant way ("12", "-3").</summary>
    internal static int ParseInteger(string number) => int.Parse(number, CultureInfo.InvariantCulture);

    /// <summary>"+3", "-1", "+0".</summary>
    internal static string Signed(int number) => (number >= 0 ? "+" : "") + number.ToString(CultureInfo.InvariantCulture);

    /// <summary>A JSON value as text, numbers written the invariant way ("13", "1.5").</summary>
    internal static string ValueText(JToken? token) => token is JValue value ? value.ToString(CultureInfo.InvariantCulture) : token?.ToString() ?? "";

    /// <summary>"a, b, and c" (5e.tools joinConjunct).</summary>
    public static string JoinConjunct(IList<string> items, string conjunction = "and")
    {
        ArgumentNullException.ThrowIfNull(items);
        return items.Count switch
        {
            0 => "",
            1 => items[0],
            2 => items[0] + " " + conjunction + " " + items[1],
            _ => string.Join(", ", items.Take(items.Count - 1)) + ", " + conjunction + " " + items[^1],
        };
    }
}
