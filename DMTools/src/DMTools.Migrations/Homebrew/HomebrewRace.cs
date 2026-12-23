namespace DMTools.Migrations.Homebrew;

/// <summary>A race of the Race Points system and its traits (Homebrew/races.json); no name for the common traits.</summary>
internal sealed record HomebrewRace(string? Name, IReadOnlyList<HomebrewRaceTrait> Traits)
{
    public bool IsCommonTraits => Name is null;
}
