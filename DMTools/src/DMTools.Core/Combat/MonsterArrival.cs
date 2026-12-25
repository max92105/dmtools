namespace DMTools.Core.Combat;

/// <summary>Monsters joining the fight: who they are, how many, and their wave.</summary>
/// <param name="MonsterId">The monster.</param>
/// <param name="MonsterName">"Goblin".</param>
/// <param name="DexterityModifier">Added to each one's d20.</param>
/// <param name="HitPoints">Each one's hit points (also its max).</param>
/// <param name="ArmorClass">Each one's armor class.</param>
/// <param name="ConditionImmunities">"poisoned, frightened"; empty for none.</param>
/// <param name="Quantity">How many.</param>
/// <param name="NameOverride">A name instead of "3 - Goblin" ("Guard", numbered when several); empty for none.</param>
/// <param name="Wave">The group they arrive with (1 first).</param>
/// <param name="WaveColor">"#RRGGBB".</param>
public sealed record MonsterArrival(
    Guid MonsterId,
    string MonsterName,
    int DexterityModifier,
    int HitPoints,
    int ArmorClass,
    string ConditionImmunities,
    int Quantity,
    string NameOverride,
    int Wave,
    string WaveColor);
