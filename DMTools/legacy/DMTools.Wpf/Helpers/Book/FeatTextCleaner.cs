using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DMTools.Helpers.Book
{
    /// <summary>
    /// Tidies what is typed in the feat editor so it always prints the same way: trimmed lines, single spaces,
    /// no space before punctuation, one bullet style ("• "), at most one blank line in a row, and no
    /// "Prerequisite:" label typed into the prerequisite.
    /// </summary>
    public static class FeatTextCleaner
    {
        private static readonly Regex Spaces = new Regex(@"[ \t\u00A0]{2,}");
        private static readonly Regex SpaceBeforePunct = new Regex(@"\s+([,.;:!?)])");
        private static readonly Regex SpaceAfterParen = new Regex(@"\(\s+");
        private static readonly Regex BulletStart = new Regex(@"^[•·\-\*]\s*(?=\S)");
        // "+ 1 Bonus to AC" → "+1 Bonus to AC" at the start of a line or of an increase; "1d6 + 2" is left alone.
        private static readonly Regex PlusNumber = new Regex(@"(^|;\s*|^•\s)\+\s+(\d)");

        public static string Description(string text)
        {
            if (text == null) return null;
            var lines = new List<string>();
            foreach (string raw in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                string line = Line(raw);
                // "-5 feet" or "*" alone are not bullets: a bullet marker is followed by text.
                if (BulletStart.IsMatch(line) && !Regex.IsMatch(line, @"^-\d")) line = "• " + BulletStart.Replace(line, "");
                if (line.Length == 0 && (lines.Count == 0 || lines[lines.Count - 1].Length == 0)) continue;
                lines.Add(line);
            }
            while (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.RemoveAt(lines.Count - 1);
            return lines.Count == 0 ? null : string.Join("\n", lines);
        }

        public static string Prerequisite(string text)
        {
            string s = Line(text);
            s = Regex.Replace(s, @"^prerequisites?\s*:\s*", "", RegexOptions.IgnoreCase).TrimEnd('.', ' ');
            return s.Length == 0 ? null : s;
        }

        public static string AbilityIncrease(string text)
        {
            string s = PlusNumber.Replace(Line(text), "$1+$2").TrimEnd('.', ' ');
            return s.Length == 0 ? null : s;
        }

        public static string Name(string text) => Line(text);

        private static string Line(string text)
        {
            string s = (text ?? "").Trim();
            s = Spaces.Replace(s, " ");
            s = SpaceBeforePunct.Replace(s, "$1");
            s = SpaceAfterParen.Replace(s, "(");
            return PlusNumber.Replace(s, "$1+$2");
        }
    }
}
