namespace DMTools.Domain.Monsters;

/// <summary>One of the six abilities.</summary>
/// <param name="Id">The fixed id the database uses for it.</param>
/// <param name="Name">"Strength".</param>
/// <param name="Abbreviation">"STR".</param>
public sealed record Ability(Guid Id, string Name, string Abbreviation);
