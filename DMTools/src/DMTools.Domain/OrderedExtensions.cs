namespace DMTools.Domain;

/// <summary>Helpers for <see cref="IOrdered"/> entities.</summary>
public static class OrderedExtensions
{
    /// <summary>Gives each item its position in the sequence as its sort order (0 first).</summary>
    public static void NumberInOrder<T>(this IEnumerable<T> items) where T : IOrdered
    {
        int position = 0;
        foreach (T item in items)
        {
            item.SortOrder = position++;
        }
    }
}
