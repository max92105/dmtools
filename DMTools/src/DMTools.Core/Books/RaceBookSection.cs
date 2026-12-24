using DMTools.Domain.Races;

namespace DMTools.Core.Books;

/// <summary>A section of the Race Points book: a race (null for the common traits) and its traits, in print order.</summary>
public sealed record RaceBookSection(Race? Race, IReadOnlyList<RaceTrait> Traits)
{
    public const string CommonTitle = "Common Traits";

    /// <summary>"Elf Traits", or <see cref="CommonTitle"/>.</summary>
    public string Title => Race is null ? CommonTitle : Race.Name + " Traits";
}
