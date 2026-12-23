namespace DMTools.Domain.Classes;

/// <summary>A character class, imported from the books or homebrew. Everything is editable text.</summary>
public sealed class CharacterClass : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "";

    /// <summary>"PHB", "XGE"..., or "Homebrew".</summary>
    public string Source { get; set; } = "";

    /// <summary>Faces of the hit die: 6, 8, 10, 12; 0 for a class without one (sidekicks).</summary>
    public int HitDie { get; set; }

    /// <summary>The name of the subclass choice: "Primal Path", "Arcane Tradition"...</summary>
    public string SubclassTitle { get; set; } = "";

    public string SavingThrows { get; set; } = "";

    public string ArmorProficiencies { get; set; } = "";

    public string WeaponProficiencies { get; set; } = "";

    public string ToolProficiencies { get; set; } = "";

    public string Skills { get; set; } = "";

    public string StartingEquipment { get; set; } = "";

    public string Multiclassing { get; set; } = "";

    /// <summary>"Intelligence"...; empty for a class that casts no spells.</summary>
    public string SpellcastingAbility { get; set; } = "";

    /// <summary>"Full", "1/2", "1/3", "Pact"...; empty for a class that casts no spells.</summary>
    public string CasterProgression { get; set; } = "";

    public string Description { get; set; } = "";

    /// <summary>The class table, levels 1 to 20: Rages, Sneak Attack, Cantrips Known, spell slots...</summary>
    public IReadOnlyList<ClassTableColumn> Columns { get; set; } = [];

    public IReadOnlyList<ClassFeature> Features { get; set; } = [];
}
