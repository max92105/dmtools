namespace DMTools.Domain.Classes;

/// <summary>A column of a class table: one value for each level, 1 to 20.</summary>
public sealed record ClassTableColumn
{
    /// <summary>The common header of the spell slot columns.</summary>
    public const string SpellSlotsGroup = "Spell Slots per Spell Level";

    /// <summary>The levels of a class table.</summary>
    public const int Levels = 20;

    /// <summary>"Rages", "Sneak Attack", "1st" (a spell slot level)...</summary>
    public string Name { get; init; } = "";

    /// <summary>The common header of columns shown together (<see cref="SpellSlotsGroup"/>); empty for most.</summary>
    public string Group { get; init; } = "";

    /// <summary>One value per level, index 0 for level 1: "2", "+2", "1d6", "Unlimited", "—"...</summary>
    public IReadOnlyList<string> Values { get; init; } = [];
}
