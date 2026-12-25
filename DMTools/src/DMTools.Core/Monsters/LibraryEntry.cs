namespace DMTools.Core.Monsters;

/// <summary>An action or a trait of the library: the part, and the name of the monster it belongs to ("" for none).</summary>
public sealed record LibraryEntry<TPart>(string MonsterName, TPart Part);

/// <summary>An ability chosen to recompute a part's numbers ("STR", +4).</summary>
/// <param name="Ability">"STR", "DEX"...</param>
/// <param name="Modifier">The monster's modifier of that ability.</param>
public sealed record AbilityChoice(string Ability, int Modifier);
