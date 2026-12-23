namespace DMTools.Domain.Encounters;

/// <summary>A saved encounter: a name and its monsters (<see cref="EncounterEntry"/>).</summary>
public sealed class Encounter : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "";
}
