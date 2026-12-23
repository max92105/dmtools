using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DMTools.Helpers.Book
{
    /// <summary>
    /// Wording that reads differently from the books ("30 ft.", "HP", "Dex", "1/LR"...), reported in plain words by
    /// the editors so every feat and trait is written the same way.
    /// </summary>
    public static class StyleHints
    {
        private static readonly (Regex Rx, string Hint)[] Rules =
        {
            (new Regex(@"\b\d+\s*ft\b\.?"), "Write distances in full: \"30 feet\", not \"30 ft.\"."),
            (new Regex(@"\bHP\b"), "Write \"hit points\" instead of \"HP\"."),
            (new Regex(@"\b(?:Str|Dex|Con|Int|Wis|Cha)\b(?!\.\w)"), "Write ability names in full: \"Dexterity\", not \"Dex\"."),
            (new Regex(@"\b(?:strength|dexterity|constitution|intelligence|wisdom|charisma)\b"), "Capitalize ability names: Strength, Dexterity, Constitution, Intelligence, Wisdom, Charisma."),
            (new Regex(@"\b\d+\s*/\s*(?:LR|SR)\b|\b(?:LR|SR)\b"), "Write \"once per long rest\" instead of \"1/LR\"."),
            (new Regex(@"\b(?:once|twice) every\b", RegexOptions.IgnoreCase), "Write \"once per short rest\" rather than \"once every short rest\"."),
        };

        public static List<string> Check(string text)
        {
            var hints = new List<string>();
            if (string.IsNullOrWhiteSpace(text)) return hints;
            hints.AddRange(Rules.Where(r => r.Rx.IsMatch(text)).Select(r => r.Hint));
            if (text.Count(c => c == '*') % 2 == 1 && !Regex.IsMatch(text, @"(^|\n)\*\s"))
                hints.Add("An asterisk is alone: spell names go between two asterisks, e.g. *misty step*.");
            return hints;
        }
    }
}
