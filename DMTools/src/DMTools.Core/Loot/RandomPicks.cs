namespace DMTools.Core.Loot;

/// <summary>Random choices among the elements of a list.</summary>
public static class RandomPicks
{
    /// <summary>One element, each with a chance proportional to its weight; nothing when every weight is 0.</summary>
    public static T? PickWeighted<T>(IReadOnlyList<T> items, Func<T, int> weightOf, IDiceRoller dice)
    {
        int total = items.Sum(item => Math.Max(0, weightOf(item)));
        if (total <= 0)
        {
            return default;
        }

        int roll = dice.NextIndex(total);
        foreach (T item in items)
        {
            roll -= Math.Max(0, weightOf(item));
            if (roll < 0)
            {
                return item;
            }
        }

        return items[^1];
    }

    /// <summary>Up to <paramref name="count"/> different elements, in random order.</summary>
    public static List<T> PickDistinct<T>(IEnumerable<T> items, int count, IDiceRoller dice) =>
        [.. items.OrderBy(_ => dice.NextSortKey()).Take(Math.Max(0, count))];
}
