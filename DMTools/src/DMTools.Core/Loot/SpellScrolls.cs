using System.Globalization;
using System.Text.RegularExpressions;
using DMTools.Domain.Rules;

namespace DMTools.Core.Loot;

/// <summary>Spell scroll lines of the loot tables: "Spell Scroll (3rd Level)", "Spell Scroll (Cantrip)".</summary>
public static partial class SpellScrolls
{
    /// <summary>The level of a spell scroll line (0 for a cantrip), or null for any other line.</summary>
    public static int? LevelOf(string name)
    {
        var match = ScrollEntry().Match(name);
        if (!match.Success)
        {
            return null;
        }

        return match.Groups["cantrip"].Success ? 0 : int.Parse(match.Groups["level"].Value, CultureInfo.InvariantCulture);
    }

    /// <summary>"Spell Scroll (Cantrip)", "Spell Scroll (3rd Level)".</summary>
    public static string NameOf(int level) => level == 0 ? "Spell Scroll (Cantrip)" : $"Spell Scroll ({Ordinal.Of(level)} Level)";

    [GeneratedRegex(@"^\s*spell\s+scroll\s*\(\s*(?:(?<cantrip>cantrip)|(?<level>\d)(?:st|nd|rd|th)?[\s-]*level)\s*\)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex ScrollEntry();
}
