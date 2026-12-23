namespace DMTools.Domain.Encounters;

/// <summary>A monster of an encounter, and how many of it.</summary>
public sealed class EncounterEntry : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EncounterId { get; set; }

    public Guid MonsterId { get; set; }

    /// <summary>The monster's name when the encounter was saved, shown even if the monster is deleted since.</summary>
    public string MonsterName { get; set; } = "";

    public int Quantity { get; set; } = 1;
}
