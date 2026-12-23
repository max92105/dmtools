namespace DMTools.Migrations.Homebrew;

/// <summary>A healing potion with the ruleset's formula (Homebrew/potions.json).</summary>
internal sealed record HomebrewPotion(string Name, string Properties, string Description);
