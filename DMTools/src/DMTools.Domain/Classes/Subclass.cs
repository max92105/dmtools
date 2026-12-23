namespace DMTools.Domain.Classes;

/// <summary>A subclass (Path of the Berserker, School of Evocation...).</summary>
public sealed class Subclass : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>The class it belongs to.</summary>
    public Guid ClassId { get; set; }

    public string Name { get; set; } = "";

    /// <summary>"Berserker", "Evocation"...</summary>
    public string ShortName { get; set; } = "";

    public string Source { get; set; } = "";

    /// <summary>For a subclass that grants spellcasting (Eldritch Knight, Arcane Trickster).</summary>
    public string SpellcastingAbility { get; set; } = "";

    public string CasterProgression { get; set; } = "";

    public string Description { get; set; } = "";

    /// <summary>Columns the subclass adds to the class table (the Eldritch Knight's spell slots...).</summary>
    public IReadOnlyList<ClassTableColumn> Columns { get; set; } = [];

    public IReadOnlyList<ClassFeature> Features { get; set; } = [];
}
