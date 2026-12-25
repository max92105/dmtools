namespace DMTools.Core.Encounters;

/// <summary>A monster of an encounter being built, and how many of it.</summary>
/// <param name="MonsterId">The monster (it may have been deleted since).</param>
/// <param name="MonsterName">Its name: the monster's current one, or the one kept with the encounter.</param>
/// <param name="Quantity">1 or more.</param>
public sealed record EncounterLine(Guid MonsterId, string MonsterName, int Quantity);
