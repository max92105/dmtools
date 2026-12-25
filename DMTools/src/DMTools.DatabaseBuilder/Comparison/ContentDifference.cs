namespace DMTools.DatabaseBuilder.Comparison;

/// <summary>A collection whose documents differ between two databases.</summary>
/// <param name="Collection">Its name.</param>
/// <param name="FirstCount">How many documents the first database has in it.</param>
/// <param name="SecondCount">How many the second has.</param>
/// <param name="OnlyInFirst">The documents only the first has (as text).</param>
/// <param name="OnlyInSecond">The documents only the second has.</param>
internal sealed record ContentDifference(string Collection, int FirstCount, int SecondCount, IReadOnlyList<string> OnlyInFirst, IReadOnlyList<string> OnlyInSecond)
{
    /// <summary>The collections whose documents differ, by name.</summary>
    public static IReadOnlyList<ContentDifference> Between(DatabaseContent first, DatabaseContent second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        var differences = new List<ContentDifference>();
        foreach (string collection in first.Collections.Keys.Union(second.Collections.Keys).Order(StringComparer.Ordinal))
        {
            IReadOnlyList<string> left = first.Collections.GetValueOrDefault(collection) ?? [];
            IReadOnlyList<string> right = second.Collections.GetValueOrDefault(collection) ?? [];
            List<string> onlyLeft = Minus(left, right);
            List<string> onlyRight = Minus(right, left);
            if (onlyLeft.Count + onlyRight.Count > 0)
            {
                differences.Add(new ContentDifference(collection, left.Count, right.Count, onlyLeft, onlyRight));
            }
        }

        return differences;
    }

    /// <summary>The documents of <paramref name="from"/> that <paramref name="other"/> has not (as many times as they repeat).</summary>
    private static List<string> Minus(IReadOnlyList<string> from, IReadOnlyList<string> other)
    {
        Dictionary<string, int> left = other.GroupBy(document => document, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        var missing = new List<string>();
        foreach (string document in from)
        {
            if (left.TryGetValue(document, out int count) && count > 0)
            {
                left[document] = count - 1;
            }
            else
            {
                missing.Add(document);
            }
        }

        return missing;
    }
}
