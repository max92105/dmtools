using DMTools.Domain;

namespace DMTools.Presentation.Configuration;

/// <summary>Where a <see cref="LookupListViewModel"/>'s entries are kept, and how many monsters use a name.</summary>
/// <param name="Load">The entries, in the list's order.</param>
/// <param name="Save">Adds or renames an entry.</param>
/// <param name="Delete">Deletes an entry.</param>
/// <param name="MonstersUsing">How many monsters have the name (ignoring case).</param>
public sealed record LookupListStore(
    Func<IReadOnlyList<LookupEntry>> Load,
    Action<LookupEntry> Save,
    Action<Guid> Delete,
    Func<string, int> MonstersUsing);
