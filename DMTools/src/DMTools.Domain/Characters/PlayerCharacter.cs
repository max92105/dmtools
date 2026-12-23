namespace DMTools.Domain.Characters;

/// <summary>A player character of the table, with what the DM needs in a fight.</summary>
public sealed class PlayerCharacter : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "";

    public int Level { get; set; } = 1;

    public int ArmorClass { get; set; }

    public int MaxHp { get; set; }

    public int InitiativeBonus { get; set; }

    public int PassivePerception { get; set; }
}
