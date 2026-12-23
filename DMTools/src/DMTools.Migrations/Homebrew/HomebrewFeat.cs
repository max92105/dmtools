namespace DMTools.Migrations.Homebrew;

/// <summary>A feat of the homebrew ruleset (Homebrew/feats.json).</summary>
internal sealed record HomebrewFeat(string Name, string? Prerequisite, string? AbilityIncrease, string Description);
