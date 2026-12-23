namespace DMTools.Domain.Monsters;

/// <summary>The six abilities, with the ids the database has always used for them.</summary>
public static class Abilities
{
    public static readonly Ability Strength = new(new Guid("101e14dc-3839-43a0-8a1f-93c37ac68991"), "Strength", "STR");
    public static readonly Ability Dexterity = new(new Guid("8cd29246-1cf6-4a2f-99b9-f12d65194367"), "Dexterity", "DEX");
    public static readonly Ability Constitution = new(new Guid("d0143a99-0c0a-42bd-b03c-3b1ee942f2c1"), "Constitution", "CON");
    public static readonly Ability Intelligence = new(new Guid("399c5b0e-8ca9-40f7-8725-d32d91e05e27"), "Intelligence", "INT");
    public static readonly Ability Wisdom = new(new Guid("2a992f03-0789-4000-a2d7-880e46f81c8a"), "Wisdom", "WIS");
    public static readonly Ability Charisma = new(new Guid("2776a74b-7b1f-4e3d-8ba4-d9355b1ccab5"), "Charisma", "CHA");

    /// <summary>In the order of a stat block.</summary>
    public static readonly IReadOnlyList<Ability> All = [Strength, Dexterity, Constitution, Intelligence, Wisdom, Charisma];
}
