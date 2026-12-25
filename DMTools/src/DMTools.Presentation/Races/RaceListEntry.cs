using DMTools.Core.Books;
using DMTools.Domain.Races;

namespace DMTools.Presentation.Races;

/// <summary>An entry of the races list: the common traits (no race), or a race; with its number of traits.</summary>
/// <param name="Race">The race; null for the common traits.</param>
/// <param name="TraitCount">How many traits it has.</param>
public sealed record RaceListEntry(Race? Race, int TraitCount)
{
    /// <summary>The race's id; <see cref="Guid.Empty"/> for the common traits (as a common trait's race id).</summary>
    public Guid Id => Race?.Id ?? Guid.Empty;

    public bool IsCommon => Race is null;

    /// <summary>"Elf", or "Common Traits".</summary>
    public string Name => Race?.Name ?? RaceBookSection.CommonTitle;
}
