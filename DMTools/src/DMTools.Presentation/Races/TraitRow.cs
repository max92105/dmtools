using DMTools.Core.Books;
using DMTools.Domain.Races;

namespace DMTools.Presentation.Races;

/// <summary>A trait in the traits list, with the name of its race (shown while searching every race).</summary>
/// <param name="Trait">The trait.</param>
/// <param name="RaceName">"Elf", or "Common".</param>
/// <param name="ShowsRace">Whether the row says the race (the search shows traits of every race).</param>
public sealed record TraitRow(RaceTrait Trait, string RaceName, bool ShowsRace)
{
    public string Name => Trait.Name;

    /// <summary>"3", or "−2" for a drawback, as the book prints it.</summary>
    public string Cost => RaceBook.Cost(Trait.Cost);

    /// <summary>A trait with a negative cost: it gives Race Points back.</summary>
    public bool IsDrawback => Trait.Cost < 0;

    public string Description => Trait.Description;
}
