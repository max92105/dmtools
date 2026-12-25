using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Monsters;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>A special trait: Keen Smell, Pack Tactics, Spellcasting...</summary>
public sealed partial class TraitRow : PartRow<MonsterTrait>
{
    public TraitRow(MonsterTrait loaded)
        : base(loaded)
    {
        Name = loaded.Name;
        Description = loaded.Description;
        AttackBonus = loaded.AttackBonus;
    }

    [ObservableProperty]
    public partial string Name { get; set; }

    [ObservableProperty]
    public partial string Description { get; set; }

    [ObservableProperty]
    public partial int AttackBonus { get; set; }

    /// <summary>Takes every field of the trait (one of the library applied to the monster).</summary>
    public void TakeFrom(MonsterTrait trait)
    {
        ArgumentNullException.ThrowIfNull(trait);
        Name = trait.Name;
        Description = trait.Description;
        AttackBonus = trait.AttackBonus;
    }

    public static TraitRow New() => new(new MonsterTrait());

    protected override void WriteTo(MonsterTrait part)
    {
        part.Name = Name.Trim();
        part.Description = Description.Trim();
        part.AttackBonus = AttackBonus;
    }
}
