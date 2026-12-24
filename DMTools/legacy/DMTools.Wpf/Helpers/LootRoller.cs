using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DMTools.Helpers
{
    /// <summary>Dice and weighted random picks for the loot generator.</summary>
    public static class LootRoller
    {
        /// <summary>The randomness of the rolls; settable so a test replays them with a seeded one.</summary>
        public static Random Random { get; set; } = new Random();

        /// <summary>"3", "1d4", "2d6+1", "4d6*100", "2d6 × 10" (the multiplier is optional).</summary>
        public const string DicePattern = @"(?:\d{1,9}|\d{0,3}d\d{1,4}(?:[+-]\d{1,6})?)(?:\s*[*x×]\s*\d{1,6})?";

        // Bounded digit counts: no overflow when parsing.
        private static readonly Regex DiceRegex = new Regex(@"^(?:(\d{1,9})|(\d{0,3})d(\d{1,4})([+-]\d{1,6})?)(?:[*x×](\d{1,6}))?$", RegexOptions.Compiled);

        /// <summary>Rolls "3", "1d4", "2d6+1", "4d6*100"... Invalid or empty text counts as 1.</summary>
        public static int RollQuantity(string expression)
        {
            string e = Normalize(expression);
            if (e.Length == 0) return 1;

            var m = DiceRegex.Match(e);
            if (!m.Success) return 1;

            long total;
            if (m.Groups[1].Success) total = long.Parse(m.Groups[1].Value);
            else
            {
                int count = m.Groups[2].Value.Length > 0 ? int.Parse(m.Groups[2].Value) : 1;
                int faces = Math.Max(1, int.Parse(m.Groups[3].Value));
                total = m.Groups[4].Success ? int.Parse(m.Groups[4].Value) : 0;
                for (int i = 0; i < Math.Min(count, 1000); i++) total += Random.Next(1, faces + 1);
            }
            if (m.Groups[5].Success) total *= long.Parse(m.Groups[5].Value);
            return (int)Math.Max(0, Math.Min(int.MaxValue, total));
        }

        /// <summary>True when the text is a valid quantity ("2", "1d4", "2d6+1", "3d6*10").</summary>
        public static bool IsValidQuantity(string expression)
        {
            string e = Normalize(expression);
            return e.Length > 0 && DiceRegex.IsMatch(e);
        }

        private static string Normalize(string expression) => (expression ?? "").Replace(" ", "").ToLowerInvariant();

        /// <summary>Picks one element, each with a chance proportional to its weight.</summary>
        public static T PickWeighted<T>(IList<T> items, Func<T, int> weight)
        {
            int total = items.Sum(i => Math.Max(0, weight(i)));
            if (total <= 0) return default(T);
            int roll = Random.Next(total);
            foreach (var item in items)
            {
                roll -= Math.Max(0, weight(item));
                if (roll < 0) return item;
            }
            return items.Last();
        }

        /// <summary>Picks up to <paramref name="count"/> different elements at random.</summary>
        public static List<T> PickDistinct<T>(IList<T> items, int count)
            => items.OrderBy(_ => Random.Next()).Take(Math.Max(0, count)).ToList();
    }
}
