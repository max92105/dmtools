namespace DMTools.Domain.Monsters;

/// <summary>One of the 18 skills.</summary>
/// <param name="Id">The fixed id the database uses for it.</param>
/// <param name="Name">"Animal Handling".</param>
/// <param name="Ability">The ability it uses.</param>
public sealed record Skill(Guid Id, string Name, Ability Ability);
